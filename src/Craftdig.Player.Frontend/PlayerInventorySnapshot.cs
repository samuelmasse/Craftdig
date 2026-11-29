namespace Craftdig;

public sealed class PlayerInventorySnapshot
{
    private readonly ItemSlot[] armor = new ItemSlot[Slots.ArmorCount];
    private readonly ItemSlot[] inventory = new ItemSlot[Slots.InventoryCount];
    private readonly ItemSlot[] hotBar = new ItemSlot[Slots.HotBarCount];
    private readonly ItemSlot[] craft = new ItemSlot[Slots.CraftCount];
    private readonly ItemSlot[] station = new ItemSlot[Slots.DoubleChestCount];
    private StationKind stationKind;
    private int stationCount;
    private int gridSize;
    private Vec3i table;
    private ItemSlot cursor;
    private int hotBarIndex;

    public long Revision { get; private set; }

    public void Capture(PlayerEnt player)
    {
        player.ArmorSlots.CopyTo(armor);
        player.InventorySlots.CopyTo(inventory);
        player.HotBarSlots.CopyTo(hotBar);
        player.CraftSlots.CopyTo(craft);
        gridSize = player.CraftGridSize;
        stationKind = player.OpenStation;
        stationCount = player.StationSlotCount;

        if (stationCount > 0)
            player.StationSlots.CopyTo(station);
        table = player.CraftTableLocation;
        cursor = player.Offhand;
        hotBarIndex = player.HotBarIndex;
        Revision = player.InventoryRevision;
    }

    public void Restore(PlayerEnt player)
    {
        player.ArmorSlots.CopyFrom(armor);
        player.InventorySlots.CopyFrom(inventory);
        player.HotBarSlots.CopyFrom(hotBar);
        player.CraftSlots.CopyFrom(craft);
        player.CraftGridSize = gridSize;
        player.OpenStation = stationKind;
        player.StationSlotCount = stationCount;

        if (stationCount > 0)
            player.StationSlots.CopyFrom(station);

        player.CraftTableLocation = table;
        player.Offhand = cursor;
        player.HotBarIndex = hotBarIndex;
        player.InventoryRevision = Revision;
    }
}
