namespace Craftdig;

public class WorldPresenceRound(PresenceRoundChunkHeader firstHeader, long order)
{
    private readonly byte[]?[] chunks = new byte[firstHeader.ChunkCount][];
    private RoundState state = new() { Records = [] };

    public Hash256 RoundHash => firstHeader.RoundHash;
    public ushort ChunkCount => firstHeader.ChunkCount;
    public uint TotalChallengeCount => firstHeader.TotalChallengeCount;
    public long Order => order;
    public bool Invalid => state.Invalid;
    public bool Complete => state.Complete;
    public bool Usable => state.Usable;
    public bool Signed { get => state.Signed; set => state.Signed = value; }
    public WorldPresenceRoundFault Fault => state.Fault;
    public long LocalDeadline => state.LocalDeadline;
    public SessionId OwnRoundSessionId => state.OwnRoundSessionId;
    public PresenceChallengeRecord[] Records => state.Records;

    public void AddChunk(PresenceRoundChunkHeader header, ReadOnlySpan<byte> recordBytes)
    {
        if (state.Invalid)
            return;

        int recordCount = WireRecords.Count<PresenceChallengeRecord>(recordBytes);

        if (state.Complete ||
            header.RoundHash != RoundHash ||
            header.ChunkCount != ChunkCount ||
            header.TotalChallengeCount != TotalChallengeCount ||
            chunks[header.ChunkIndex] != null ||
            state.ReceivedRecords + recordCount > TotalChallengeCount)
        {
            Reject(WorldPresenceRoundFault.ChunkMismatch);
            return;
        }

        chunks[header.ChunkIndex] = recordBytes.ToArray();
        state.ReceivedChunks++;
        state.ReceivedRecords += recordCount;
    }

    public void CompleteRound(
        ReadOnlySpan<(ulong Sequence, Nonce256 Nonce, long Deadline)> pendingChallenges,
        long now)
    {
        if (state.Invalid || state.Complete || state.ReceivedChunks != ChunkCount)
            return;

        state.Complete = true;

        if (state.ReceivedRecords != TotalChallengeCount || !TryAssembleRecords(out var records))
        {
            Reject(WorldPresenceRoundFault.ChunkMismatch);
            return;
        }

        if (!PresenceRoundDigest.TryCompute(records, out var computedHash) || computedHash != RoundHash)
        {
            Reject(WorldPresenceRoundFault.DigestMismatch);
            return;
        }

        state.Records = records;
        MatchOwnChallenge(pendingChallenges, now);
    }

    public bool ContainsSession(SessionId sessionId) =>
        PresenceChallengeRecords.ContainsSession(state.Records, sessionId);

    private bool TryAssembleRecords([NotNullWhen(true)] out PresenceChallengeRecord[]? records)
    {
        records = new PresenceChallengeRecord[state.ReceivedRecords];
        int recordIndex = 0;

        foreach (var chunk in chunks)
        {
            if (chunk == null)
            {
                records = null;
                return false;
            }

            for (int offset = 0; offset < chunk.Length; offset += PresenceChallengeRecord.Size)
            {
                if (!PresenceChallengeRecord.TryRead(
                        chunk.AsSpan(offset, PresenceChallengeRecord.Size),
                        out records[recordIndex++]))
                {
                    records = null;
                    return false;
                }
            }
        }

        return true;
    }

    private void MatchOwnChallenge(
        ReadOnlySpan<(ulong Sequence, Nonce256 Nonce, long Deadline)> pendingChallenges,
        long now)
    {
        int ownMatches = 0;
        long ownDeadline = 0;
        SessionId ownSessionId = default;

        foreach (ref readonly var record in state.Records.AsSpan())
        {
            foreach (ref readonly var challenge in pendingChallenges)
            {
                if (record.Sequence == challenge.Sequence && record.Nonce == challenge.Nonce)
                {
                    ownMatches++;
                    ownDeadline = challenge.Deadline;
                    ownSessionId = record.SessionId;
                }
            }
        }

        if (ownMatches == 1 && now <= ownDeadline)
        {
            state.Usable = true;
            state.LocalDeadline = ownDeadline;
            state.OwnRoundSessionId = ownSessionId;
        }
        else state.Fault = WorldPresenceRoundFault.OwnChallengeUnusable;
    }

    private void Reject(WorldPresenceRoundFault fault)
    {
        state.Invalid = true;
        state.Usable = false;
        state.Fault = fault;
    }

    private struct RoundState
    {
        public int ReceivedChunks;
        public int ReceivedRecords;
        public bool Invalid;
        public bool Complete;
        public bool Usable;
        public bool Signed;
        public WorldPresenceRoundFault Fault;
        public long LocalDeadline;
        public SessionId OwnRoundSessionId;
        public PresenceChallengeRecord[] Records;
    }
}
