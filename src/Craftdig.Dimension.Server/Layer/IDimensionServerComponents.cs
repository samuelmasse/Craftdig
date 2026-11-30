namespace Craftdig;

[Components]
public interface IDimensionServerComponents
{
    // Ent synchronization
    Vec2i? SyncCloc { get; set; }
    bool IsOwnerSyncPublished { get; set; }

    // Player
    Queue<MovePlayerCommand>? PendingMovement { get; set; }
    int PendingMovementWait { get; set; }
    bool IsSpawnReserved { get; set; }
}
