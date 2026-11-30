namespace Craftdig;

public class NetSocket(Log log, TcpClient tcp, Stream stream)
{
    private readonly NetSocketRing ring = new();
    private byte[] buffer = [];
    private SocketLayerState layers;
    private TransportState transport = new() { MaxMessageSize = ProtocolLimits.MaxMessageSize, Tag = "" };

    public bool Connected => Volatile.Read(ref transport.Disconnected) == 0 && tcp.Connected;
    public EndPoint? Ip => tcp.Client.RemoteEndPoint;
    public ref long MaxMessageSize => ref transport.MaxMessageSize;

    public string Tag
    {
        get => Volatile.Read(ref transport.Tag);
        set => Volatile.Write(ref transport.Tag, value);
    }

    public bool IsTransportSecure
    {
        get => Volatile.Read(ref transport.IsSecure);
        set => Volatile.Write(ref transport.IsSecure, value);
    }

    public T GetOrCreateConnectionState<T>(Func<T> factory) where T : class
    {
        if (Volatile.Read(ref layers.Connection) is T existing)
            return existing;

        var created = factory();
        return (T)(Interlocked.CompareExchange(ref layers.Connection, created, null) ?? created);
    }

    public T GetOrCreateWorldState<T>(Func<T> factory) where T : class
    {
        if (layers.World is T existing)
            return existing;

        var created = factory();
        layers.World = created;
        return created;
    }

    public T GetOrCreateDimensionState<T>(Func<T> factory) where T : class
    {
        if (layers.Dimension is T existing)
            return existing;

        var created = factory();
        layers.Dimension = created;
        return created;
    }

    public bool TryGet(out NetMessage msg)
    {
        msg = default;

        Span<byte> tb = stackalloc byte[2];
        if (!Read(tb))
            return false;

        ushort type = BinaryPrimitives.ReadUInt16BigEndian(tb);
        if (type == 0)
            throw new InvalidDataException($"Message type is invalid: {type}");

        Span<byte> sb = stackalloc byte[4];
        if (!Read(sb))
            return false;

        int size = BinaryPrimitives.ReadInt32BigEndian(sb);

        if (size < 0 || size > transport.MaxMessageSize)
            throw new InvalidDataException($"Message size is invalid: {size}");

        if (buffer.Length < size)
            buffer = new byte[(int)BitOperations.RoundUpToPowerOf2((uint)size)];

        var data = buffer.AsSpan(0, size);
        if (!Read(data))
            return false;

        msg = new(type, data);
        return true;
    }

    public void Push(CancellationToken ct)
    {
        while (Connected && ring.Wait(ct))
        {
            while (ring.TryDequeueWrite(out var segment, out int start, out int end))
            {
                stream.Write(segment.AsSpan(start, end - start));
                ring.AdvanceSent(end);
            }
        }
    }

    public bool TrySend(ushort type, ReadOnlySpan<byte> cmd, ReadOnlySpan<byte> data)
    {
        if (ring.TryEnqueue(type, cmd, data, out int needed))
            return true;

        if (Connected && log.Level >= LogLevel.Trace)
            log.Trace("Socket {0} unable to send ({1}) {2} bytes", Tag, type, needed);

        return false;
    }

    public void Send(ushort type, ReadOnlySpan<byte> cmd, ReadOnlySpan<byte> data)
    {
        if (!TrySend(type, cmd, data))
            Disconnect();
    }

    public void Send<C, D>(C cmd, ReadOnlySpan<D> data)
        where C : unmanaged, ICommand where D : unmanaged
    {
        var cmdBytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref cmd, 1));
        var dataBytes = MemoryMarshal.AsBytes(data);
        TraceSend<C>(cmdBytes.Length + dataBytes.Length);
        Send(C.CommandId, cmdBytes, dataBytes);
    }

    public void SendRaw<C>(ReadOnlySpan<byte> body)
        where C : ICommand
    {
        if (body.Length > ProtocolLimits.MaxMessageSize)
            throw new ArgumentOutOfRangeException(nameof(body), body.Length, "The raw command body exceeds the protocol message limit.");

        TraceSend<C>(body.Length);
        Send(C.CommandId, body, []);
    }

    public bool TrySendRaw<C>(ReadOnlySpan<byte> body)
        where C : ICommand
    {
        if (body.Length > ProtocolLimits.MaxMessageSize)
            throw new ArgumentOutOfRangeException(nameof(body), body.Length, "The raw command body exceeds the protocol message limit.");

        TraceSend<C>(body.Length);
        return TrySend(C.CommandId, body, []);
    }

    public bool TrySend<C>()
        where C : unmanaged, ICommand
    {
        C command = default;
        var commandBytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref command, 1));
        return TrySend(C.CommandId, commandBytes, []);
    }

    public void Send<C, D>(in C cmd, Span<D> data)
        where C : unmanaged, ICommand where D : unmanaged =>
        Send(cmd, (ReadOnlySpan<D>)data);

    public void Send<C>(in C cmd)
        where C : unmanaged, ICommand =>
        Send<C, byte>(cmd, []);

    public void Send<C, D>(ReadOnlySpan<D> data)
        where C : unmanaged, ICommand where D : unmanaged =>
        Send<C, D>(default, data);

    public void Send<C, D>(Span<D> data)
        where C : unmanaged, ICommand where D : unmanaged =>
        Send<C, D>(default, (ReadOnlySpan<D>)data);

    public void Send<C>()
        where C : unmanaged, ICommand =>
        Send<C, byte>(default, []);

    public void Disconnect()
    {
        if (Interlocked.Exchange(ref transport.Disconnected, 1) != 0)
            return;

        stream.Dispose();
        tcp.Dispose();
        ring.Close();
    }

    // The owner calls this only after I/O and every metadata consumer have finished.
    public void ReleaseState()
    {
        Disconnect();
        ring.Dispose();
    }

    private bool Read(Span<byte> dst)
    {
        int r = 0;

        while (r < dst.Length)
        {
            int n = stream.Read(dst[r..]);
            if (n == 0)
                return false;

            r += n;
        }

        return true;
    }

    private void TraceSend<C>(int bodyLength) where C : ICommand
    {
        if (log.Level >= LogLevel.Trace)
            log.Trace("Socket {0} -> {1} ({2}) {3} bytes", Tag, typeof(C).Name, C.CommandId, bodyLength + ProtocolLimits.FrameHeaderSize);
    }

    private struct SocketLayerState
    {
        public object? Connection;
        public object? World;
        public object? Dimension;
    }

    private struct TransportState
    {
        public long MaxMessageSize;
        public string Tag;
        public int Disconnected;
        public bool IsSecure;
    }
}
