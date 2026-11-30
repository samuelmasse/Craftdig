namespace Craftdig;

[Components]
public interface IDimensionComponents
{
    // Rigid
    [Saved][Synced][ComponentToString] bool IsRigid { get; set; }
    [Saved][Synced(EntSyncAudience.Observers)] Vec3d Position { get; set; }
    [Saved] Vec3d Velocity { get; set; }
    [Saved][Synced] Box3d HitBox { get; set; }

    // Player
    [Synced][ComponentToString] bool IsPlayer { get; set; }
    EntMutIdx WorldPlayer { get; set; }
    [Saved][Synced(EntSyncAudience.Observers)] Vec3 LookAt { get; set; }
    [Saved][Synced(EntSyncAudience.Owner, Slots.ArmorCount)] ItemSlot[]? ArmorSlots { get; set; }
    [Saved][Synced(EntSyncAudience.Owner, Slots.InventoryCount)] ItemSlot[]? InventorySlots { get; set; }
    [Saved][Synced(EntSyncAudience.Owner, Slots.HotBarCount)] ItemSlot[]? HotBarSlots { get; set; }
    [Saved][Synced(EntSyncAudience.Owner, Slots.CraftCount)] ItemSlot[]? CraftSlots { get; set; }
    bool NeedsCraftRecovery { get; set; }
    [Synced(EntSyncAudience.Owner)] int CraftGridSize { get; set; }
    [Synced(EntSyncAudience.Owner)] Vec3i OpenContainerLocation { get; set; }
    [Synced(EntSyncAudience.Owner)] StationKind OpenStation { get; set; }
    [Synced(EntSyncAudience.Owner)] int StationSlotCount { get; set; }
    [Synced(EntSyncAudience.Owner, Slots.DoubleChestCount)] ItemSlot[]? StationViewSlots { get; set; }
    Guid FirstStationId { get; set; }
    Guid SecondStationId { get; set; }
    Vec3i FirstStationLocation { get; set; }
    Vec3i SecondStationLocation { get; set; }
    [Synced(EntSyncAudience.Owner)] int CookPercent { get; set; }
    [Synced(EntSyncAudience.Owner)] int FuelPercent { get; set; }

    // Placed chests and furnaces
    [Saved] StationKind StoredStation { get; set; }
    [Saved] ItemSlot[]? StoredSlots { get; set; }
    [Saved] int BurnRemaining { get; set; }
    [Saved] int BurnDuration { get; set; }
    [Saved] int CookTicks { get; set; }

    // Player inventory and movement state
    [Saved][Synced(EntSyncAudience.Owner)] ItemSlot Offhand { get; set; }
    [Saved][Synced(EntSyncAudience.Owner)] int HotBarIndex { get; set; }
    [Saved][Synced(EntSyncAudience.Owner)] long InventoryRevision { get; set; }
    [Saved] bool IsFlying { get; set; }
    [Saved] bool IsSprinting { get; set; }
    [Synced(EntSyncAudience.Observers)] bool IsCrouching { get; set; }

    [Saved] bool IsProjectile { get; set; }

    [Saved][Synced] Ent DroppedItem { get; set; }
    // Each loose item represents one unit plus any extras stacked with it.
    [Saved] int ExtraDropCount { get; set; }
    [Saved] int DropDamage { get; set; }
    [Synced] ItemPickup Pickup { get; set; }

    // Chunk
    [ComponentToString] bool IsChunk { get; set; }
    [ComponentToString] Vec2i Cloc { get; set; }
    ChunkBlocks? ChunkBlocks { get; set; }
    ChunkLight? ChunkLight { get; set; }
    bool IsLightReady { get; set; }

    // Rigid
    Vec3d PrevPosition { get; set; }
    Vec3i CollisionNormal { get; set; }

    // Player action state
    MovementStep Movement { get; set; }
    ConstructionStep Construction { get; set; }
    [Synced] Vec3i MiningLocation { get; set; }
    [Synced] int CrackStage { get; set; }
    Ent MiningBlock { get; set; }
    Ent MiningTool { get; set; }
    int MiningTicks { get; set; }

    // Player selection state
    BlockSelection? BlockSelection { get; set; }
    Vec3d BlockSelectionPosition { get; set; }
    long BlockSelectionLastComputed { get; set; }

    // Player movement permissions
    [Synced(EntSyncAudience.Owner)] bool IsCreativePlayer { get; set; }
    [Synced(EntSyncAudience.Owner)] bool CanSprint { get; set; }
    [Synced(EntSyncAudience.Owner)] bool CanJump { get; set; }
    [Synced(EntSyncAudience.Owner)] bool CanMove { get; set; }

    // Networking
    bool IsRemote { get; set; }
    RemotePositionInterpolation RemotePosition { get; set; }
    RemoteLookAtInterpolation RemoteLookAt { get; set; }

    // Controls chunk loading
    bool IsSeer { get; set; }
}
