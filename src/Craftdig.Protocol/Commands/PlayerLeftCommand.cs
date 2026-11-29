namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct PlayerLeftCommand(Guid PlayerId) : ICommand
{
    public static ushort CommandId => (ushort)Commands.PlayerLeft;
}
