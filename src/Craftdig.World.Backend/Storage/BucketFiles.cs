namespace Craftdig;

public class BucketFiles
{
    private readonly string index;
    private readonly string[] buckets;

    public string Index => index;
    public ReadOnlySpan<string> Buckets => buckets;

    public BucketFiles(string dir, int count)
    {
        index = Path.Join(dir, "Index.crhi");
        buckets = new string[count];

        for (int i = 0; i < buckets.Length; i++)
            buckets[i] = Path.Join(dir, $"Bucket{i}.crhb");
    }
}
