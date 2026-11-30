namespace Craftdig;

public static class ServerSocketExtensions
{
    extension(NetSocket socket)
    {
        public ServerSocketState ServerState => socket.GetOrCreateConnectionState(static () => new ServerSocketState());
    }
}
