namespace Craftdig;

public class PlayerInventorySnapshot
{
    private readonly ItemSlot[] armor = new ItemSlot[Slots.ArmorCount];
    private readonly ItemSlot[] inventory = new ItemSlot[Slots.InventoryCount];
    private readonly ItemSlot[] hotBar = new ItemSlot[Slots.HotBarCount];
    private readonly ItemSlot[] craft = new ItemSlot[Slots.CraftCount];
    private readonly ItemSlot[] station = new ItemSlot[Slots.DoubleChestCount];
    private Metadata metadata;

    public long Revision => metadata.Revision;

    public void Capture(EntMutIdx player)
    {
        player.ArmorSlots.CopyTo(armor);
        player.InventorySlots.CopyTo(inventory);
        player.HotBarSlots.CopyTo(hotBar);
        player.CraftSlots.CopyTo(craft);
        metadata.GridSize = player.CraftGridSize;
        metadata.StationKind = player.OpenStation;
        metadata.StationCount = player.StationSlotCount;

        if (metadata.StationCount > 0)
            player.StationSlots.CopyTo(station);

        metadata.Table = player.CraftTableLocation;
        metadata.Cursor = player.Offhand;
        metadata.HotBarIndex = player.HotBarIndex;
        metadata.Revision = player.InventoryRevision;
    }

    public void Restore(EntMutIdx player)
    {
        player.ArmorSlots.CopyFrom(armor);
        player.InventorySlots.CopyFrom(inventory);
        player.HotBarSlots.CopyFrom(hotBar);
        player.CraftSlots.CopyFrom(craft);
        player.CraftGridSize = metadata.GridSize;
        player.OpenStation = metadata.StationKind;
        player.StationSlotCount = metadata.StationCount;

        if (metadata.StationCount > 0)
            player.StationSlots.CopyFrom(station);

        player.CraftTableLocation = metadata.Table;
        player.Offhand = metadata.Cursor;
        player.HotBarIndex = metadata.HotBarIndex;
        player.InventoryRevision = metadata.Revision;
    }

    private struct Metadata
    {
        public StationKind StationKind;
        public int StationCount;
        public int GridSize;
        public Vec3i Table;
        public ItemSlot Cursor;
        public int HotBarIndex;
        public long Revision;
    }
}
