namespace Craftdig;

[Dimension]
public class DimensionTreeGenerator(
    ModuleNative blocks,
    ModuleWoods woods,
    WorldMeta world,
    DimensionEnt dimension,
    DimensionTerrainLanding landing)
{
    private const int TreeCellSize = 8;
    private const uint PresenceThreshold = (uint)(65536 * 0.44);

    private readonly (WoodFamily[] Species, int TotalWeight) forest = woods.ForDimension(dimension);

    public void Generate(ChunkBlocks chunk, Vec2i cloc, ReadOnlySpan<int> surface)
    {
        if (forest.Species.Length == 0)
            return;

        var origin = cloc * SectionSize;

        // Each cell contains its whole crown, so neighboring chunks can generate independently.
        for (int y = 0; y < SectionSize; y += TreeCellSize)
        {
            for (int x = 0; x < SectionSize; x += TreeCellSize)
            {
                var cell = origin + (x, y);
                ulong hash = SampleCell(cell);

                if ((hash & 0xFFFF) >= PresenceThreshold)
                    continue;

                var trunk = new Vec2i(x + 2 + (int)((hash >> 16) & 0b11), y + 2 + (int)((hash >> 18) & 0b11));
                int ground = surface[trunk.Y * SectionSize + trunk.X];

                if (ground < 0 || landing.DistanceTo(origin + trunk) <= 3)
                    continue;

                int height = 4 + (int)((hash >> 20) & 0b11);
                GrowTree(chunk, new(trunk, ground), height, Species(hash >> 22));
            }
        }
    }

    private ulong SampleCell(Vec2i cell)
    {
        Span<byte> key = stackalloc byte[2 * sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(key, cell.X);
        BinaryPrimitives.WriteInt32LittleEndian(key[sizeof(int)..], cell.Y);
        return XxHash3.HashToUInt64(key, world.Seed);
    }

    private WoodFamily Species(ulong bits)
    {
        var species = forest.Species;

        if (species.Length == 1)
            return species[0];

        int pick = (int)(bits % (uint)forest.TotalWeight);

        for (int i = 0; i < species.Length - 1; i++)
        {
            pick -= species[i].TreeWeight;

            if (pick < 0)
                return species[i];
        }

        return species[^1];
    }

    private void GrowTree(ChunkBlocks chunk, Vec3i ground, int height, WoodFamily wood)
    {
        int crown = ground.Z + height;

        if (crown + 1 >= HeightSize)
            return;

        for (int z = ground.Z + 1; z <= crown; z++)
            chunk[new(ground.Xy, z)] = wood.Log;

        for (int z = crown - 2; z <= crown + 1; z++)
        {
            int radius = z == crown + 1 ? 1 : 2;

            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Abs(dx) + Math.Abs(dy) > radius + 1)
                        continue;

                    var loc = new Vec3i(ground.X + dx, ground.Y + dy, z);

                    if (chunk[loc] == blocks.AirBlock)
                        chunk[loc] = wood.Leaves;
                }
            }
        }
    }
}
