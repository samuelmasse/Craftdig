namespace Craftdig;

[Player]
public class PlayerSections(
    DimensionBlocksRaw blocksRaw,
    DimensionBlockChanges blockChanges,
    PlayerSectionUpdateReceiver sectionUpdateReceiver,
    PlayerSectionUpdateQueue sectionUpdateQueue)
{
    public void Frame()
    {
        int count = sectionUpdateQueue.Count;

        while (count > 0 && sectionUpdateQueue.TryDequeue(out var item))
        {
            count--;
            var (sloc, blocks) = item;

            if (!blocksRaw.TryGetChunkBlocks(sloc.Xy, out var chunkBlocks))
            {
                sectionUpdateReceiver.Return(blocks);
                continue;
            }

            var slice = chunkBlocks.Slice(sloc.Z);

            for (int z = 0; z < SectionSize; z++)
            {
                for (int y = 0; y < SectionSize; y++)
                {
                    for (int x = 0; x < SectionSize; x++)
                    {
                        var dt = new Vec3i(x, y, z);
                        var index = dt.ToInnerIndex();

                        if (blocks[index] != slice[index])
                            blockChanges.Add(sloc * SectionSize + dt, slice[index]);

                        slice[index] = blocks[index];
                    }
                }
            }

            sectionUpdateReceiver.Return(blocks);
        }
    }
}
