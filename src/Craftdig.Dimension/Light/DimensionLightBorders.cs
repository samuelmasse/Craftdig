namespace Craftdig;

[Dimension]
public class DimensionLightBorders(DimensionEnt dimension, DimensionLightsRaw lights)
{
    public void Seed(Vec2i cloc, Queue<Vec3i> blockIncrease, Queue<Vec3i> skyIncrease)
    {
        int minX = cloc.X * SectionSize;
        int minY = cloc.Y * SectionSize;
        int maxX = minX + SectionMask;
        int maxY = minY + SectionMask;

        // Exclude the 4 interior corners on the horizontal passes so they are seeded once.
        SeedStoredBoundary((minX, minY), (0, 1), SectionSize, blockIncrease, skyIncrease);
        SeedStoredBoundary((minX - 1, minY), (0, 1), SectionSize, blockIncrease, skyIncrease);
        SeedStoredBoundary((maxX, minY), (0, 1), SectionSize, blockIncrease, skyIncrease);
        SeedStoredBoundary((maxX + 1, minY), (0, 1), SectionSize, blockIncrease, skyIncrease);
        SeedStoredBoundary((minX + 1, minY), (1, 0), SectionSize - 2, blockIncrease, skyIncrease);
        SeedStoredBoundary((minX, minY - 1), (1, 0), SectionSize, blockIncrease, skyIncrease);
        SeedStoredBoundary((minX + 1, maxY), (1, 0), SectionSize - 2, blockIncrease, skyIncrease);
        SeedStoredBoundary((minX, maxY + 1), (1, 0), SectionSize, blockIncrease, skyIncrease);

        if (!dimension.HasSkyLight)
            return;

        for (int i = 0; i < SectionSize; i++)
        {
            SeedSkyBoundary((minX, minY + i), (minX - 1, minY + i), skyIncrease);
            SeedSkyBoundary((maxX, minY + i), (maxX + 1, minY + i), skyIncrease);
            SeedSkyBoundary((minX + i, minY), (minX + i, minY - 1), skyIncrease);
            SeedSkyBoundary((minX + i, maxY), (minX + i, maxY + 1), skyIncrease);
        }
    }

    private void SeedStoredBoundary(
        Vec2i first,
        Vec2i step,
        int count,
        Queue<Vec3i> blockIncrease,
        Queue<Vec3i> skyIncrease)
    {
        if (!lights.TryGetChunkLight(first.ToCloc(), out var light))
            return;

        SeedChannel(LightChannel.Block, blockIncrease);
        SeedChannel(LightChannel.Sky, skyIncrease);

        void SeedChannel(LightChannel channel, Queue<Vec3i> queue)
        {
            for (int sz = 0; sz < SectionHeight; sz++)
            {
                if (!light.MayHaveStoredLight(channel, sz))
                    continue;

                for (int z = 0; z < SectionSize; z++)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var loc = new Vec3i(first + step * i, sz * SectionSize + z);

                        if (light.Stored(channel, loc) != 0)
                            queue.Enqueue(loc);
                    }
                }
            }
        }
    }

    private void SeedSkyBoundary(Vec2i inside, Vec2i outside, Queue<Vec3i> skyIncrease)
    {
        int insideHeight = NeighborSkyHeight(inside.X, inside.Y, HeightSize);
        int outsideHeight = NeighborSkyHeight(outside.X, outside.Y, HeightSize);

        if (insideHeight == HeightSize || outsideHeight == HeightSize)
            return;

        Vec2i source = insideHeight <= outsideHeight ? inside : outside;
        int start = Math.Min(insideHeight, outsideHeight);
        int end = Math.Max(insideHeight, outsideHeight);

        for (int z = start; z < end; z++)
            skyIncrease.Enqueue(new(source, z));
    }

    private int NeighborSkyHeight(int x, int y, int fallback)
    {
        if (!lights.TryGetChunkLight(new Vec2i(x, y).ToCloc(), out var light))
            return fallback;

        int column = ((y & SectionMask) << SectionBits) | (x & SectionMask);
        return light.SkyHeight[column];
    }
}
