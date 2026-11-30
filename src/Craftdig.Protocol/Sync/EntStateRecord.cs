namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly struct EntStateRecord(Guid id, EntStateFlags flags, ushort componentCount)
{
    public readonly Guid Id = id;
    public readonly EntStateFlags Flags = flags;
    public readonly ushort ComponentCount = componentCount;
}
