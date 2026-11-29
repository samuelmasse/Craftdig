namespace Craftdig;

[Dimension]
public class DimensionRegionThreadChunkReader(
    Log log,
    DimensionEnt dimension,
    DimensionRegionThreadStates states,
    DimensionRegionThreadReader reader)
{
    public uint Read(ChunkBlocks blocks, Vec2i cloc)
    {
        var state = states[cloc.ToRloc()];
        var offset = cloc - state.Origin.Xy;
        bool existing = false;

        for (int z = 0; z < SectionHeight; z++)
        {
            var entry = state.Index[new(offset, z)];
            existing |= entry.Bucket != 0 || entry.Count != 0 || entry.Offset != 0;
        }

        if (!existing)
            return uint.MaxValue;

        uint missing = 0;
        for (int z = 0; z < SectionHeight; z++)
        {
            var entry = state.Index[new(offset, z)];
            if (reader.Read(state, entry, blocks, z) is not { } reason)
                continue;

            bool hasBucket = entry.Bucket > 0 && entry.Bucket < state.Files.Buckets.Length;
            var path = hasBucket ? state.Files.Buckets[entry.Bucket] : state.Files.Index;
            log.Warn("Regenerating {0} section {1} from {2}: {3}", dimension.Name, new Vec3i(cloc, z), path, reason);
            missing |= 1u << z;
        }

        return missing;
    }
}
