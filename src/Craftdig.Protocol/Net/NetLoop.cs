namespace Craftdig;

public class NetLoop(Log log)
{
    private readonly Action<NetSocket, NetMessage>[] handlers = new Action<NetSocket, NetMessage>[ushort.MaxValue + 1];

    public void Run(NetSocket ns) => RunUntil(ns, static () => false);

    public void RunUntil(NetSocket ns, Func<bool> stop)
    {
        while (!stop())
        {
            if (!ns.TryGet(out var msg))
                break;

            var handler = handlers[msg.Type] ??
                throw new InvalidDataException($"Unrecognized message type: {msg.Type}");

            handler(ns, msg);
        }
    }

    public void Register(ushort type, Action<NetSocket, NetMessage> handler) =>
        handlers[type] = handler;

    public void RegisterRaw<C>(RawCommandHandler handler)
        where C : ICommand =>
        Register(C.CommandId, (ns, msg) =>
        {
            TraceReceive<C>(ns, msg.Data.Length);
            handler(ns, msg.Data);
        });

    public void RegisterGuarded<C>(RawCommandValidator validate, RawCommandHandler handler)
        where C : ICommand =>
        RegisterRaw<C>((ns, data) =>
        {
            if (!validate(data))
            {
                DisconnectMalformed<C>(ns, data.Length);
                return;
            }

            handler(ns, data);
        });

    public void RegisterDecoded<C, V>(CommandDecoder<V> decoder, Action<NetSocket, V> handler)
        where C : ICommand =>
        RegisterRaw<C>((ns, data) =>
        {
            if (!decoder(data, out var value))
            {
                DisconnectMalformed<C>(ns, data.Length);
                return;
            }

            handler(ns, value);
        });

    public void Register<C, D>(Action<NetSocket, C, ReadOnlySpan<D>> handler)
        where C : unmanaged, ICommand where D : unmanaged
    {
        int header = Unsafe.SizeOf<C>();

        Register(C.CommandId, (ns, msg) =>
        {
            if (msg.Data.Length < header)
                throw new InvalidDataException($"Message {C.CommandId} is shorter than its command header.");

            TraceReceive<C>(ns, msg.Data.Length);

            var cmd = MemoryMarshal.AsRef<C>(msg.Data[..header]);
            var data = msg.Data[header..];

            if (data.Length % Unsafe.SizeOf<D>() != 0)
                throw new InvalidDataException($"Message {C.CommandId} has an incomplete payload element.");

            var items = MemoryMarshal.Cast<byte, D>(data);
            handler(ns, cmd, items);
        });
    }

    public void Register<C>(Action<NetSocket> handler)
        where C : unmanaged, ICommand =>
        RegisterFixed<C>((ns, _) => handler(ns));

    public void Register<C>(Action<NetSocket, C> handler)
        where C : unmanaged, ICommand =>
        RegisterFixed(handler);

    public void Register<C, D>(Action<NetSocket, ReadOnlySpan<D>> handler)
        where C : unmanaged, ICommand where D : unmanaged =>
        Register<C, D>((ns, _, items) => handler(ns, items));

    public void Register<C>(Action handler)
        where C : unmanaged, ICommand =>
        RegisterFixed<C>((_, _) => handler());

    public void Register<C>(Action<C> handler)
        where C : unmanaged, ICommand =>
        RegisterFixed<C>((_, cmd) => handler(cmd));

    public void Register<C, D>(Action<C, ReadOnlySpan<D>> handler)
        where C : unmanaged, ICommand where D : unmanaged =>
        Register<C, D>((_, cmd, data) => handler(cmd, data));

    public void Register<C, D>(Action<ReadOnlySpan<D>> handler)
        where C : unmanaged, ICommand where D : unmanaged =>
        Register<C, D>((_, _, data) => handler(data));

    private void RegisterFixed<C>(Action<NetSocket, C> handler)
        where C : unmanaged, ICommand
    {
        int header = Unsafe.SizeOf<C>();

        Register(C.CommandId, (ns, msg) =>
        {
            if (msg.Data.Length != header)
                throw new InvalidDataException($"Message {C.CommandId} has unexpected length {msg.Data.Length}.");

            TraceReceive<C>(ns, msg.Data.Length);
            handler(ns, MemoryMarshal.AsRef<C>(msg.Data));
        });
    }

    private void TraceReceive<C>(NetSocket ns, int length) where C : ICommand
    {
        if (log.Level >= LogLevel.Trace)
            log.Trace("Socket {0} <- {1} ({2}) {3} bytes", ns.Tag, typeof(C).Name, C.CommandId, length);
    }

    private void DisconnectMalformed<C>(NetSocket ns, int bytes) where C : ICommand
    {
        log.Warn("Socket {0} sent a malformed {1} frame ({2} bytes); disconnecting", ns.Tag, typeof(C).Name, bytes);
        ns.Disconnect();
    }
}
