namespace Craftdig;

[Dimension]
public class DimensionContext(
    DimensionRigids rigids,
    DimensionMovement movement,
    DimensionBlockChanges blockChanges,
    DimensionLightChanges lightChanges,
    DimensionChunkCollector chunkCollector,
    DimensionSelected selected)
{
    public void Tick()
    {
        selected.Tick();
        movement.Tick();
        rigids.Tick();
    }

    public void Frame()
    {
        blockChanges.Clear();
        lightChanges.Clear();
        chunkCollector.Frame();
    }
}
