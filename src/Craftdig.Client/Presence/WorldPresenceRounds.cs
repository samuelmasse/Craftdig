namespace Craftdig;

[World]
public class WorldPresenceRounds(WorldIdentityCache identityCache, WorldIdentityLedger ledger)
{
    private const int MaxPendingProofs = ProtocolLimits.MaxPresencePlayers * ProtocolLimits.MaxPresenceActiveRounds;

    private RoundStore store = new()
    {
        Rounds = [],
        PendingProofs = [],
        ReceivedProofs = [],
        DuplicateProofs = [],
        ProofTicketByPlayer = [],
        ScratchKeys = [],
    };

    public IReadOnlyList<WorldPresenceRound> All => store.Rounds;

    public WorldPresenceRound? Find(Hash256 roundHash)
    {
        foreach (var round in store.Rounds)
        {
            if (round.RoundHash == roundHash)
                return round;
        }

        return null;
    }

    public void AcceptChunk(
        PresenceRoundChunkHeader header,
        ReadOnlySpan<byte> recordBytes,
        ReadOnlySpan<(ulong Sequence, Nonce256 Nonce, long Deadline)> pendingChallenges,
        long now)
    {
        var round = Find(header.RoundHash);

        if (round == null)
        {
            if (store.Rounds.Count == ProtocolLimits.MaxPresenceActiveRounds)
                Evict(OldestRound());

            round = new(header, ++store.RoundOrder);
            store.Rounds.Add(round);
        }

        round.AddChunk(header, recordBytes);

        if (!round.Complete && !round.Invalid)
            round.CompleteRound(pendingChallenges, now);
    }

    public Guid? RegisterProofRecord(Hash256 roundHash, PresenceProofRecord proof)
    {
        var key = (roundHash, proof.TicketHash);

        if (store.ReceivedProofs.Count >= MaxPendingProofs && !store.ReceivedProofs.Contains(key))
            return null;

        if (!store.ReceivedProofs.Add(key))
        {
            store.DuplicateProofs.Add(key);
            return ledger.TryGetTicket(proof.TicketHash, out var duplicateTicket)
                ? duplicateTicket.PlayerId
                : null;
        }

        if (store.PendingProofs.Count < MaxPendingProofs)
            store.PendingProofs.Add((roundHash, proof));

        return null;
    }

    public bool TryTakeProof(
        long now,
        Action<Guid> onExpiredProofPlayer,
        out Hash256 roundHash,
        out PresenceProofRecord proof)
    {
        DropExpiredProofs(now, onExpiredProofPlayer);

        int backgroundReady = -1;
        int playerListReady = -1;
        int selected = -1;
        bool playerListOpen = identityCache.IsPlayerListOpen;

        for (int i = 0; i < store.PendingProofs.Count && selected < 0; i++)
        {
            var (candidateRoundHash, candidateProof) = store.PendingProofs[i];
            var round = Find(candidateRoundHash)!;

            if (!round.Complete || !round.Usable || !ledger.TryGetTicket(candidateProof.TicketHash, out var ticket))
                continue;

            if (identityCache.IsEntPresent(ticket.PlayerId))
                selected = i;
            else if (playerListOpen && playerListReady < 0)
                playerListReady = i;
            else if (backgroundReady < 0)
                backgroundReady = i;
        }

        if (selected < 0)
            selected = playerListReady >= 0 ? playerListReady : backgroundReady;

        if (selected < 0)
        {
            roundHash = default;
            proof = default;
            return false;
        }

        (roundHash, proof) = store.PendingProofs[selected];
        store.PendingProofs.RemoveAt(selected);
        return true;
    }

    public bool HasDuplicateProof(Hash256 roundHash, Hash256 ticketHash) =>
        store.DuplicateProofs.Contains((roundHash, ticketHash));

    public bool HasDuplicateProofForTicket(Hash256 ticketHash)
    {
        foreach (var (_, duplicateTicketHash) in store.DuplicateProofs)
        {
            if (duplicateTicketHash == ticketHash)
                return true;
        }

        return false;
    }

    public bool RecordProofTicket(Hash256 roundHash, Guid playerId, Hash256 ticketHash)
    {
        var key = (roundHash, playerId);

        if (store.ProofTicketByPlayer.TryGetValue(key, out var priorTicketHash) && priorTicketHash != ticketHash)
            return false;

        store.ProofTicketByPlayer[key] = ticketHash;
        return true;
    }

    public void DropPendingProofs(Hash256 ticketHash) =>
        store.PendingProofs.RemoveAll(pending => pending.Proof.TicketHash == ticketHash);

    public void DropTicketProofs(HashSet<Hash256> ticketHashes)
    {
        store.PendingProofs.RemoveAll(pending => ticketHashes.Contains(pending.Proof.TicketHash));
        store.ReceivedProofs.RemoveWhere(key => ticketHashes.Contains(key.TicketHash));
        store.DuplicateProofs.RemoveWhere(key => ticketHashes.Contains(key.TicketHash));
    }

    public void ForgetPlayer(Guid playerId)
    {
        store.ScratchKeys.Clear();

        foreach (var key in store.ProofTicketByPlayer.Keys)
        {
            if (key.PlayerId == playerId)
                store.ScratchKeys.Add(key);
        }

        foreach (var key in store.ScratchKeys)
            store.ProofTicketByPlayer.Remove(key);
    }

    public void Clear()
    {
        store.Rounds.Clear();
        store.PendingProofs.Clear();
        store.ReceivedProofs.Clear();
        store.DuplicateProofs.Clear();
        store.ProofTicketByPlayer.Clear();
        store.ScratchKeys.Clear();
    }

    private void DropExpiredProofs(long now, Action<Guid> onExpiredProofPlayer)
    {
        for (int i = store.PendingProofs.Count - 1; i >= 0; i--)
        {
            var (candidateRoundHash, candidateProof) = store.PendingProofs[i];
            var round = Find(candidateRoundHash);

            if (round == null || round.Invalid || (round.Complete && now > round.LocalDeadline))
            {
                if (ledger.TryGetTicket(candidateProof.TicketHash, out var staleTicket))
                    onExpiredProofPlayer(staleTicket.PlayerId);

                store.PendingProofs.RemoveAt(i);
            }
        }
    }

    private void Evict(WorldPresenceRound round)
    {
        store.Rounds.Remove(round);
        store.PendingProofs.RemoveAll(pending => pending.RoundHash == round.RoundHash);
        store.ReceivedProofs.RemoveWhere(key => key.RoundHash == round.RoundHash);
        store.DuplicateProofs.RemoveWhere(key => key.RoundHash == round.RoundHash);
        store.ScratchKeys.Clear();

        foreach (var key in store.ProofTicketByPlayer.Keys)
        {
            if (key.RoundHash == round.RoundHash)
                store.ScratchKeys.Add(key);
        }

        foreach (var key in store.ScratchKeys)
            store.ProofTicketByPlayer.Remove(key);
    }

    private WorldPresenceRound OldestRound()
    {
        var oldest = store.Rounds[0];

        for (int i = 1; i < store.Rounds.Count; i++)
        {
            if (store.Rounds[i].Order < oldest.Order)
                oldest = store.Rounds[i];
        }

        return oldest;
    }

    private struct RoundStore
    {
        public List<WorldPresenceRound> Rounds;
        public List<(Hash256 RoundHash, PresenceProofRecord Proof)> PendingProofs;
        public HashSet<(Hash256 RoundHash, Hash256 TicketHash)> ReceivedProofs;
        public HashSet<(Hash256 RoundHash, Hash256 TicketHash)> DuplicateProofs;
        public Dictionary<(Hash256 RoundHash, Guid PlayerId), Hash256> ProofTicketByPlayer;
        public List<(Hash256 RoundHash, Guid PlayerId)> ScratchKeys;
        public long RoundOrder;
    }
}
