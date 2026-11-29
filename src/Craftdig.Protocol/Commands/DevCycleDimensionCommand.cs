namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct DevCycleDimensionCommand : ICommand
{
    public static ushort CommandId => (ushort)Commands.DevCycleDimension;
}
