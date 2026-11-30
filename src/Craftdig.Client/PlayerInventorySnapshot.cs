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
        Slots.CopyTo(player.ArmorSlots, armor);
        Slots.CopyTo(player.InventorySlots, inventory);
        Slots.CopyTo(player.HotBarSlots, hotBar);
        Slots.CopyTo(player.CraftSlots, craft);
        metadata.GridSize = player.CraftGridSize;
        metadata.StationKind = player.OpenStation;
        metadata.StationCount = player.StationSlotCount;

        if (metadata.StationCount > 0)
            Slots.CopyTo(player.StationViewSlots, station);

        metadata.ContainerLocation = player.OpenContainerLocation;
        metadata.Cursor = player.Offhand;
        metadata.HotBarIndex = player.HotBarIndex;
        metadata.Revision = player.InventoryRevision;
    }

    public void Restore(EntMutIdx player)
    {
        player.ArmorSlots = Slots.CopyFrom(player.ArmorSlots, armor);
        player.InventorySlots = Slots.CopyFrom(player.InventorySlots, inventory);
        player.HotBarSlots = Slots.CopyFrom(player.HotBarSlots, hotBar);
        player.CraftSlots = Slots.CopyFrom(player.CraftSlots, craft);
        player.CraftGridSize = metadata.GridSize;
        player.OpenStation = metadata.StationKind;
        player.StationSlotCount = metadata.StationCount;
        player.StationViewSlots = metadata.StationCount > 0 ? Slots.CopyFrom(player.StationViewSlots, station) : null;
        player.OpenContainerLocation = metadata.ContainerLocation;
        player.Offhand = metadata.Cursor;
        player.HotBarIndex = metadata.HotBarIndex;
        player.InventoryRevision = metadata.Revision;
    }

    private struct Metadata
    {
        public StationKind StationKind;
        public int StationCount;
        public int GridSize;
        public Vec3i ContainerLocation;
        public ItemSlot Cursor;
        public int HotBarIndex;
        public long Revision;
    }
}
