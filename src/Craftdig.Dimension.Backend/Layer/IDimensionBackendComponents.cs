namespace Craftdig;

[Components]
public interface IDimensionBackendComponents
{
    bool AwaitingConstructionInput { get; set; }
    long PickupAfter { get; set; }
    Guid ThrownBy { get; set; }
    long ThrowerPickupAfter { get; set; }

    // Chunk
    bool IsChunkComponentsLoaded { get; set; }
}
