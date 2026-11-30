namespace Craftdig;

public class BucketLayout
{
    private readonly int[] sizes;
    private readonly int unit;

    public int Count => sizes.Length;
    public ReadOnlySpan<int> Sizes => sizes;
    public int Unit => unit;

    public BucketLayout(int unit, int count)
    {
        this.unit = unit;
        sizes = new int[count];

        int scale = 1;

        for (int i = 1; i < sizes.Length; i++)
        {
            sizes[i] = scale * unit;
            scale *= 2;
        }
    }

    public int BestFit(int bytes)
    {
        if (bytes <= 0)
            return 0;

        ulong units = ((ulong)bytes + (uint)unit - 1) / (uint)unit;
        int bucket = 65 - BitOperations.LeadingZeroCount(units - 1);

        if (bucket >= sizes.Length)
            throw new InvalidDataException($"Record size {bytes} exceeds maximum bucket size {sizes[^1]}.");

        return bucket;
    }
}
