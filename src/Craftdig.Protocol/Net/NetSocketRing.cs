namespace Craftdig;

public class NetSocketRing
{
    private readonly Lock gate = new();
    private readonly SemaphoreSlim semaphore = new(0);
    private readonly byte[][] segments =
    [
        new byte[ProtocolLimits.SegmentSize],
        new byte[ProtocolLimits.SegmentSize],
        new byte[ProtocolLimits.SegmentSize],
        new byte[ProtocolLimits.SegmentSize],
    ];
    private readonly int[] commitIndex = [0, 0, 0, 0];
    private readonly int[] sendCommitIndex = [0, 0, 0, 0];
    private long segmentIndex;
    private long sendIndex;
    private RingFlags flags;

    public bool TryEnqueue(ushort type, ReadOnlySpan<byte> cmd, ReadOnlySpan<byte> data, out int needed)
    {
        int bodyLength = cmd.Length + data.Length;
        needed = ProtocolLimits.FrameHeaderSize + bodyLength;

        lock (gate)
        {
            if (flags.Closed || flags.Disposed)
                return false;

            long slot = segmentIndex % segments.Length;
            var segment = segments[slot];
            int offset = commitIndex[slot];

            if (segment.Length - offset < needed)
            {
                long nextSegmentIndex = segmentIndex + 1;

                if (needed > segment.Length || nextSegmentIndex - sendIndex >= segments.Length)
                    return false;

                segmentIndex = nextSegmentIndex;
                slot = nextSegmentIndex % segments.Length;
                segment = segments[slot];
                offset = commitIndex[slot];
            }

            BinaryPrimitives.WriteUInt16BigEndian(segment.AsSpan(offset), type);
            offset += sizeof(ushort);
            BinaryPrimitives.WriteInt32BigEndian(segment.AsSpan(offset), bodyLength);
            offset += sizeof(int);
            cmd.CopyTo(segment.AsSpan(offset));
            offset += cmd.Length;
            data.CopyTo(segment.AsSpan(offset));
            commitIndex[slot] += needed;

            if (!flags.Signaled)
            {
                flags.Signaled = true;
                semaphore.Release();
            }

            return true;
        }
    }

    public bool Wait(CancellationToken ct)
    {
        try
        {
            semaphore.Wait(ct);
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    public bool TryDequeueWrite(out byte[] segment, out int start, out int end)
    {
        lock (gate)
        {
            while (!flags.Closed && !flags.Disposed)
            {
                long rindex = sendIndex % segments.Length;
                int committed = commitIndex[rindex];
                int sent = sendCommitIndex[rindex];

                if (sent < committed)
                {
                    segment = segments[rindex];
                    start = sent;
                    end = committed;
                    return true;
                }

                if (segmentIndex > sendIndex)
                {
                    commitIndex[rindex] = 0;
                    sendCommitIndex[rindex] = 0;
                    sendIndex++;
                    continue;
                }

                flags.Signaled = false;
                break;
            }
        }

        segment = null!;
        start = 0;
        end = 0;
        return false;
    }

    public void AdvanceSent(int end)
    {
        lock (gate)
            sendCommitIndex[sendIndex % segments.Length] = end;
    }

    public void Close()
    {
        lock (gate)
        {
            flags.Closed = true;

            if (!flags.Disposed && !flags.Signaled)
            {
                flags.Signaled = true;
                semaphore.Release();
            }
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (flags.Disposed)
                return;

            flags.Closed = true;
            flags.Disposed = true;
            semaphore.Dispose();
        }
    }

    private struct RingFlags
    {
        public bool Closed;
        public bool Signaled;
        public bool Disposed;
    }
}
