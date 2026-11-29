namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct DimensionReadyCommand : ICommand
{
    public static ushort CommandId => (ushort)Commands.DimensionReady;
}
