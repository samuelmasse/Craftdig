namespace Craftdig;

[World]
public class WorldPresenceProcessor(
    Log log,
    ModuleIdentityTrust identityTrust,
    WorldIdentitySession identitySession,
    WorldPresenceInbox inbox,
    WorldIdentityLedger ledger,
    WorldPresenceRounds rounds,
    WorldPresenceRoster roster,
    WorldProofVerifier verifier)
{
    public bool Step(
        ReadOnlySpan<(ulong Sequence, Nonce256 Nonce, long Deadline)> pendingChallenges,
        CancellationToken cancellationToken)
    {
        bool worked = ProcessRoundMessage(pendingChallenges);
        worked |= ProcessIdentityMessage(cancellationToken);
        worked |= ProcessProofMessage();

        int verificationBudget = 128;

        while (verificationBudget-- > 0 && verifier.VerifyNext())
            worked = true;

        verifier.SignRounds();
        roster.PublishIfDue(Stopwatch.GetTimestamp(), verifier.ForgetPublicKey);
        return worked;
    }

    public void Clear()
    {
        rounds.Clear();
        ledger.Clear();
        verifier.Clear();
        roster.Clear();
    }

    private bool ProcessRoundMessage(ReadOnlySpan<(ulong Sequence, Nonce256 Nonce, long Deadline)> pendingChallenges)
    {
        if (!inbox.TryDequeue(WorldPresenceLane.Round, out var body))
            return false;

        if (!PresenceRoundChunkCommandCodec.TryRead(body, out var header, out var recordBytes))
        {
            log.Warn("Queued presence round chunk failed a second decode; bytes: {0}", body.Length);
            return true;
        }

        rounds.AcceptChunk(header, recordBytes, pendingChallenges, Stopwatch.GetTimestamp());
        return true;
    }

    private bool ProcessIdentityMessage(CancellationToken cancellationToken)
    {
        if (!inbox.TryDequeue(WorldPresenceLane.Identity, out var rawTicket))
            return false;

        if (identitySession.ServerContext == null)
            return true;

        try
        {
            var ticket = identityTrust.Validate(rawTicket, identitySession.ServerContext, out _, cancellationToken);

            if (ticket != null)
                AcceptTicket(ticket, rawTicket, Stopwatch.GetTimestamp());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        return true;
    }

    private bool ProcessProofMessage()
    {
        if (!inbox.TryDequeue(WorldPresenceLane.Proof, out var body))
            return false;

        if (!PresenceProofBatchCommandCodec.TryRead(body, out var roundHash, out var recordBytes))
        {
            log.Warn("Queued presence proof batch failed a second decode; bytes: {0}", body.Length);
            return true;
        }

        var round = rounds.Find(roundHash);

        if (round == null || round.Invalid)
            return true;

        int recordCount = WireRecords.Count<PresenceProofRecord>(recordBytes);

        for (int i = 0; i < recordCount; i++)
        {
            if (WireRecords.TryReadAt(recordBytes, i, out PresenceProofRecord proof) &&
                rounds.RegisterProofRecord(roundHash, proof) is { } duplicatePlayerId)
                roster.MarkInvalid(duplicatePlayerId);
        }

        return true;
    }

    private void AcceptTicket(ValidatedIdentityTicket ticket, ReadOnlySpan<byte> rawTicket, long activityTimestamp)
    {
        var change = ledger.Add(ticket, rawTicket);

        foreach (Guid playerId in change.InvalidPlayers)
            roster.MarkInvalid(playerId);

        if (change.EvictedTicket is { } evicted)
            rounds.DropPendingProofs(evicted);

        if (!change.Stored)
            return;

        if (rounds.HasDuplicateProofForTicket(ticket.TicketHash))
            roster.MarkInvalid(ticket.PlayerId);

        roster.Touch(ticket.PlayerId, activityTimestamp);
    }
}
