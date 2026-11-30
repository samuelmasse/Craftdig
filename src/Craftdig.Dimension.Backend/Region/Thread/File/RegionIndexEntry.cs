namespace Craftdig;

public struct RegionIndexEntry
{
    public const int EncodedSize = sizeof(byte) + sizeof(int) + sizeof(int);

    public byte Bucket;
    public int Offset;
    public int Count;
}
