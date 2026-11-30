namespace Craftdig;

public class ServerPresenceRound
{
    public const int ProofBatchRecordCapacity = 16;

    public static readonly long DrainingRoundLifetime = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(15));
    public static readonly long RoundFanoutWindow = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(4));
    public static readonly long ProofFanoutDelay = MonotonicTime.DurationTicks(TimeSpan.FromSeconds(1));

    private RoundData data;

    public long Id => data.Id;
    public long StartedTimestamp => data.StartedTimestamp;
    public Hash256 RoundHash => data.RoundHash;
    public PresenceChallengeRecord[] Records => data.Records;
    public byte[][] Chunks => data.Chunks;
    public List<byte[]> ProofBatches => data.ProofBatches;

    public ServerPresenceRound(long id, long startedTimestamp, PresenceChallengeRecord[] records)
    {
        if (!PresenceRoundDigest.TryCompute(records, out var roundHash))
            throw new InvalidDataException("The presence round was not canonically ordered.");

        data = new()
        {
            Id = id,
            StartedTimestamp = startedTimestamp,
            RoundHash = roundHash,
            Records = records,
            Chunks = EncodeChunks(records, roundHash),
            ProofBatches = [],
            PendingProofs = new PresenceProofRecord[ProofBatchRecordCapacity],
        };
    }

    public bool Contains(SessionId sessionId) =>
        PresenceChallengeRecords.ContainsSession(data.Records, sessionId);

    public void AddProof(PresenceProofRecord proof, long timestamp)
    {
        if (data.PendingProofCount == 0)
            data.PendingProofTimestamp = timestamp;

        data.PendingProofs[data.PendingProofCount++] = proof;

        if (data.PendingProofCount == data.PendingProofs.Length)
            FlushProofs();
    }

    public void FlushProofsIfDue(long timestamp, long maximumDelay)
    {
        if (data.PendingProofCount != 0 && timestamp - data.PendingProofTimestamp >= maximumDelay)
            FlushProofs();
    }

    public void FlushProofs()
    {
        if (data.PendingProofCount == 0)
            return;

        int bodySize = PresenceProofBatchCommandCodec.HeaderSize + data.PendingProofCount * PresenceProofRecord.Size;
        var body = new byte[bodySize];

        if (!PresenceProofBatchCommandCodec.TryWrite(
                body,
                data.RoundHash,
                data.PendingProofs.AsSpan(0, data.PendingProofCount),
                out int written) || written != body.Length)
            throw new InvalidDataException("The presence proof batch could not be encoded.");

        data.ProofBatches.Add(body);
        data.PendingProofCount = 0;
    }

    private static byte[][] EncodeChunks(PresenceChallengeRecord[] records, Hash256 roundHash)
    {
        int chunkCount = (records.Length + PresenceRoundChunkCommandCodec.MaxRecordCount - 1) /
            PresenceRoundChunkCommandCodec.MaxRecordCount;
        var chunks = new byte[chunkCount][];

        for (int chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
        {
            int recordOffset = chunkIndex * PresenceRoundChunkCommandCodec.MaxRecordCount;
            int recordCount = Math.Min(
                PresenceRoundChunkCommandCodec.MaxRecordCount,
                records.Length - recordOffset);
            int bodySize = PresenceRoundChunkCommandCodec.HeaderSize + recordCount * PresenceChallengeRecord.Size;
            var body = new byte[bodySize];
            var header = new PresenceRoundChunkHeader(
                roundHash,
                (ushort)chunkIndex,
                (ushort)chunkCount,
                (uint)records.Length);

            if (!PresenceRoundChunkCommandCodec.TryWrite(
                    body,
                    header,
                    records.AsSpan(recordOffset, recordCount),
                    out int written) || written != body.Length)
                throw new InvalidDataException("The presence round chunk could not be encoded.");

            chunks[chunkIndex] = body;
        }

        return chunks;
    }

    private struct RoundData
    {
        public long Id;
        public long StartedTimestamp;
        public Hash256 RoundHash;
        public PresenceChallengeRecord[] Records;
        public byte[][] Chunks;
        public List<byte[]> ProofBatches;
        public PresenceProofRecord[] PendingProofs;
        public int PendingProofCount;
        public long PendingProofTimestamp;
    }
}
