namespace Craftdig;

public static class Slots
{
    public const int ChestCount = 27;
    public const int DoubleChestCount = ChestCount * 2;
    public const int FurnaceCount = 3;
    public const int FurnaceInput = 0;
    public const int FurnaceFuel = 1;
    public const int FurnaceOutput = 2;
    public const int CraftCount = 9;
    public const int ArmorCount = 4;
    public const int HotBarCount = 9;

    public const int InventoryRows = 3;
    public const int InventoryCount = HotBarCount * InventoryRows;

    extension<T>(T ent) where T : IEntMut
    {
        public ItemSlot Offhand
        {
            get => new(ent.OffhandEnt, ent.OffhandCount, ent.OffhandDamage);
            set
            {
                ent.OffhandEnt = value.Item;
                ent.OffhandCount = value.Count;
                ent.OffhandDamage = value.Damage;
            }
        }

        public SlotArray CraftSlots => From<
            DimensionComponents.CraftSlotCounts,
            DimensionComponents.CraftSlotEnts,
            DimensionComponents.CraftSlotDamage,
            T>(ent, CraftCount);

        public SlotArray StationSlots => From<
            DimensionComponents.StationViewCounts,
            DimensionComponents.StationViewItems,
            DimensionComponents.StationViewDamage,
            T>(ent, DoubleChestCount);

        public SlotArray StoredSlots => From<
            DimensionComponents.StoredCounts,
            DimensionComponents.StoredItems,
            DimensionComponents.StoredDamage,
            T>(ent, ent.StoredStation == StationKind.Furnace ? FurnaceCount : ChestCount);

        public int OpenSlotCount => ent.OpenStation != StationKind.None ? ent.StationSlotCount : ent.CraftGridSize;

        public SlotArray ArmorSlots => From<
            DimensionComponents.ArmorSlotCounts,
            DimensionComponents.ArmorSlotEnts,
            DimensionComponents.ArmorSlotDamage,
            T>(ent, ArmorCount);

        public SlotArray HotBarSlots => From<
            DimensionComponents.HotBarSlotCounts,
            DimensionComponents.HotBarSlotEnts,
            DimensionComponents.HotBarSlotDamage,
            T>(ent, HotBarCount);

        public SlotArray InventorySlots => From<
            DimensionComponents.InventorySlotCounts,
            DimensionComponents.InventorySlotEnts,
            DimensionComponents.InventorySlotDamage,
            T>(ent, InventoryCount);
    }

    public static int Store(IEntMut player, ItemSlot stack, InventoryContainer? destination = null)
    {
        int left = stack.Count;

        while (left > 0 && FindRoom(player, stack.Item, destination) is { } room)
        {
            var (slots, index) = room;
            int previous = slots[index].Count;
            int move = Math.Min(left, stack.Item.MaxStack - previous);
            slots[index] = stack.WithCount(previous + move);
            left -= move;
        }

        return left;
    }

    public static (SlotArray, int)? FindRoom(IEntMut player, Ent item, InventoryContainer? destination = null)
    {
        if (destination.HasValue)
        {
            bool hotBar = destination == InventoryContainer.HotBar;
            var slots = hotBar ? player.HotBarSlots : player.InventorySlots;
            int length = hotBar ? HotBarCount : InventoryCount;
            return FindSlot(slots, length, item, false) ?? FindSlot(slots, length, item, true);
        }

        return FindSlot(player.HotBarSlots, Slots.HotBarCount, item, false) ??
            FindSlot(player.InventorySlots, Slots.InventoryCount, item, false) ??
            FindSlot(player.HotBarSlots, Slots.HotBarCount, item, true) ??
            FindSlot(player.InventorySlots, Slots.InventoryCount, item, true);
    }

    public static int Space(ItemSlot slot, Ent item) =>
        slot.Item == default || slot.Item == item ? item.MaxStack - slot.Count : 0;

    private static (SlotArray, int)? FindSlot(SlotArray slots, int count, Ent item, bool empty)
    {
        for (int i = 0; i < count; i++)
        {
            var slot = slots[i];

            if (empty ? slot == default : slot.Item == item && slot.Count < item.MaxStack)
                return (slots, i);
        }
        return null;
    }

    public static SlotArray<C, E, D> From<C, E, D, T>(T ent, int length) where T : IEntMut
    {
        var array = ent.Get<SlotArray<C, E, D>, SlotArray<C, E, D>>();
        if (array == null)
        {
            array = new SlotArray<C, E, D>(ent, length);
            ent.Set<SlotArray<C, E, D>, SlotArray<C, E, D>>(array);
        }

        return array;
    }
}
