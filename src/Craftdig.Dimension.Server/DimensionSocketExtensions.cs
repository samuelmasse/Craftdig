namespace Craftdig;

public static class DimensionSocketExtensions
{
    extension(NetSocket socket)
    {
        public DimensionSocketState DimensionState => socket.GetOrCreateDimensionState(static () => new DimensionSocketState());
    }
}
