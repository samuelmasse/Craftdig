namespace Craftdig;

[StructLayout(LayoutKind.Sequential)]
public struct RegionBlockEntry
{
    public const int Size = sizeof(int) * 2;

    public int Value;
    public int Count;
}
