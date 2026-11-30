namespace Craftdig;

public static class WorldSocketExtensions
{
    extension(NetSocket socket)
    {
        public WorldSocketState WorldState => socket.GetOrCreateWorldState(static () => new WorldSocketState());
    }
}
