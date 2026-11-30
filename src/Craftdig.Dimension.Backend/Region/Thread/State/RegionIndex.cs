namespace Craftdig;

public class RegionIndex
{
    public const int FileSize = RegionVolume * RegionIndexEntry.EncodedSize;

    private readonly RegionIndexEntry[] allocs = new RegionIndexEntry[RegionVolume];

    public Span<RegionIndexEntry> Entries => allocs;

    public ref RegionIndexEntry this[Vec3i offset] => ref allocs[Index(offset)];

    public int Index(Vec3i offset) =>
        offset.Z * (RegionSize * RegionSize) + offset.Y * RegionSize + offset.X;

    public void Write(Span<byte> destination)
    {
        for (int i = 0; i < allocs.Length; i++)
        {
            var entry = allocs[i];
            var slot = destination.Slice(i * RegionIndexEntry.EncodedSize, RegionIndexEntry.EncodedSize);
            slot[0] = entry.Bucket;
            BinaryPrimitives.WriteInt32LittleEndian(slot[1..], entry.Offset);
            BinaryPrimitives.WriteInt32LittleEndian(slot[(1 + sizeof(int))..], entry.Count);
        }
    }

    public void Read(ReadOnlySpan<byte> source)
    {
        int complete = Math.Min(allocs.Length, source.Length / RegionIndexEntry.EncodedSize);

        for (int i = 0; i < complete; i++)
        {
            var slot = source.Slice(i * RegionIndexEntry.EncodedSize, RegionIndexEntry.EncodedSize);
            allocs[i] = new()
            {
                Bucket = slot[0],
                Offset = BinaryPrimitives.ReadInt32LittleEndian(slot[1..]),
                Count = BinaryPrimitives.ReadInt32LittleEndian(slot[(1 + sizeof(int))..])
            };
        }

        allocs.AsSpan(complete).Clear();
    }
}
