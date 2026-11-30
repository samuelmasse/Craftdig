namespace Craftdig;

[Dimension]
public class DimensionSectionUpdateStreamer(
    DimensionBlockChanges blockChanges,
    DimensionBlocksRaw blocksRaw,
    DimensionSockets sockets,
    DimensionSectionStreamer sectionStreamer)
{
    private readonly HashSet<Vec3i> slocs = [];

    public void Tick()
    {
        foreach (var c in blockChanges.Span)
            slocs.Add(c.Loc.ToSloc());

        foreach (var sloc in slocs)
        {
            if (!blocksRaw.TryGetChunkBlocks(sloc.Xy, out var blocks))
                continue;

            if (!sectionStreamer.TryCommand(sloc, blocks, out var cmd, out var compressed))
                continue;

            foreach (var ns in sockets.Span)
            {
                if (ns.DimensionState.StreamedChunks.Contains(sloc.Xy))
                    ns.Send(cmd, compressed);
            }
        }

        slocs.Clear();
    }
}
