namespace Craftdig;

[DimensionLoader]
public class DimensionUnloader(Log log, DimensionEnt dimension, DimensionEntArena entArena, DimensionChunkArena chunkArena)
{
    public void Run()
    {
        entArena.Dispose();
        chunkArena.Dispose();
        log.Info("Dimension {0} unloaded", dimension.Name);
    }
}
