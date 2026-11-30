namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly struct EntDeleteRecord(Guid id)
{
    public readonly Guid Id = id;
}
