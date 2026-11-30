namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public record struct ChunkUpdateBlockEntry
{
    public const int Size = sizeof(int) * 2;

    public int Value;
    public int Count;
}
