namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly struct EntCreateRecord(Guid id, EntCreateFlags flags)
{
    public readonly Guid Id = id;
    public readonly EntCreateFlags Flags = flags;
}
