namespace Craftdig;

[World]
public class WorldEntRegionBuckets() : BucketLayout(Unsafe.SizeOf<Guid>(), 16);
