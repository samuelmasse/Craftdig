namespace Craftdig;

[World]
public class WorldProofVerifier(
    WorldIdentitySession identitySession,
    WorldSocket socket,
    WorldIdentityLedger ledger,
    WorldPresenceRounds rounds,
    WorldPresenceRoster roster) : IDisposable
{
    private const int MaxRecentSignedRounds = ProtocolLimits.MaxPresenceActiveRounds * 2;
    private const int MaxCachedKeys = ProtocolLimits.MaxPresencePlayers * 2;

    private readonly WorldPresenceSigningGuard signingGuard = new(MaxRecentSignedRounds);
    private readonly Hash256? serverContextHash = identitySession.ServerContext?.ComputeHash();
    private readonly Dictionary<P256PublicKey, ECDsa> ecdsaCache = [];

    public bool VerifyNext()
    {
        if (serverContextHash == null ||
            !rounds.TryTakeProof(Stopwatch.GetTimestamp(), roster.MarkProofSeen, out var roundHash, out var proof))
            return false;

        var round = rounds.Find(roundHash)!;
        ledger.TryGetTicket(proof.TicketHash, out var ticket);
        roster.MarkProofSeen(ticket!.PlayerId);

        if (rounds.HasDuplicateProof(roundHash, proof.TicketHash) ||
            roster.IsInvalid(ticket.PlayerId) ||
            !rounds.RecordProofTicket(roundHash, ticket.PlayerId, proof.TicketHash))
        {
            roster.MarkInvalid(ticket.PlayerId);
            return true;
        }

        long now = Stopwatch.GetTimestamp();

        if (!round.Usable || now > round.LocalDeadline || ticket.ExpiresAt <= DateTimeOffset.UtcNow)
            return true;

        if (!round.ContainsSession(ticket.SessionId) || !HasValidSignature(ticket, round, proof))
        {
            roster.MarkInvalid(ticket.PlayerId);
            return true;
        }

        roster.SetVerified(ticket, round.RoundHash, round.LocalDeadline);
        roster.Touch(ticket.PlayerId, now);
        return true;
    }

    public void SignRounds()
    {
        if (!identitySession.IdentityEnabled)
            return;

        long now = Stopwatch.GetTimestamp();
        signingGuard.Expire(now);
        Span<byte> body = stackalloc byte[PresenceProofCommandCodec.Size];

        foreach (var round in rounds.All)
        {
            if (signingGuard.Contains(round.RoundHash))
            {
                round.Signed = true;
                continue;
            }

            if (round.Invalid || !round.Complete || !round.Usable || round.Signed ||
                round.OwnRoundSessionId != identitySession.SessionId ||
                now > round.LocalDeadline || !signingGuard.HasCapacity)
                continue;

            var ownTicket = identitySession.GetCurrentTicket();

            if (ownTicket == null ||
                !ledger.HasTicket(ownTicket.TicketHash) ||
                !identitySession.TrySignPresence(round.RoundHash, ownTicket.TicketHash, out var signature) ||
                !signingGuard.TryRecord(round.RoundHash, round.LocalDeadline))
                continue;

            var proof = new PresenceProof(round.RoundHash, ownTicket.TicketHash, signature);
            PresenceProofCommandCodec.TryWrite(body, proof, out int written);
            socket.SendRaw<PresenceProofCommand>(body[..written]);
            round.Signed = true;
        }
    }

    public void ForgetPublicKey(P256PublicKey publicKey)
    {
        if (ecdsaCache.Remove(publicKey, out var cached))
            cached.Dispose();
    }

    public void Clear()
    {
        signingGuard.Clear();
        DisposeEcdsaCache();
    }

    public void Dispose() => Clear();

    private bool HasValidSignature(ValidatedIdentityTicket ticket, WorldPresenceRound round, PresenceProofRecord proof)
    {
        var digest = PresenceProofDigest.Compute(serverContextHash!.Value, round.RoundHash, ticket.TicketHash);

        try
        {
            return proof.Signature.VerifyHash(GetOrCreateEcdsa(ticket.PublicKey), digest);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private ECDsa GetOrCreateEcdsa(P256PublicKey publicKey)
    {
        if (ecdsaCache.TryGetValue(publicKey, out var cached))
            return cached;

        if (ecdsaCache.Count >= MaxCachedKeys)
            DisposeEcdsaCache();

        var created = publicKey.CreateEcdsa();
        ecdsaCache.Add(publicKey, created);
        return created;
    }

    private void DisposeEcdsaCache()
    {
        foreach (var cached in ecdsaCache.Values)
            cached.Dispose();

        ecdsaCache.Clear();
    }
}
