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
        public int OpenSlotCount => ent.OpenStation != StationKind.None ? ent.StationSlotCount : ent.CraftGridSize;
    }

    public static bool CanStack(ItemSlot target, ItemSlot source) =>
        target == default || target.Item == source.Item && target.Damage == source.Damage;

    public static int Space(ItemSlot target, ItemSlot source) =>
        CanStack(target, source) ? source.Item.MaxStack - target.Count : 0;

    public static int Space(ItemSlot target, Ent item) =>
        Space(target, new ItemSlot(item, 1, 0));

    public static ItemSlot Read(ItemSlot[]? slots, int index) =>
        slots != null && (uint)index < (uint)slots.Length ? slots[index] : default;

    public static ItemSlot Read(EntMutIdx ent, InventoryContainer container, int index) => container switch
    {
        InventoryContainer.Inventory => Read(ent.InventorySlots, index),
        InventoryContainer.HotBar => Read(ent.HotBarSlots, index),
        InventoryContainer.Craft => Read(ent.CraftSlots, index),
        InventoryContainer.Armor => Read(ent.ArmorSlots, index),
        InventoryContainer.Station => Read(ent.StationViewSlots, index),
        _ => default,
    };

    public static void Write(EntMutIdx ent, InventoryContainer container, int index, ItemSlot value)
    {
        switch (container)
        {
            case InventoryContainer.Inventory:
                WriteInventory(ent, index, value);
                break;
            case InventoryContainer.HotBar:
                WriteHotBar(ent, index, value);
                break;
            case InventoryContainer.Craft:
                WriteCraft(ent, index, value);
                break;
            case InventoryContainer.Armor:
                WriteArmor(ent, index, value);
                break;
            case InventoryContainer.Station:
                WriteStationView(ent, index, value);
                break;
        }
    }

    public static void WriteHotBar(EntMutIdx ent, int index, ItemSlot value)
    {
        if (Read(ent.HotBarSlots, index) == value)
            return;

        var slots = Ensure(ent.HotBarSlots, HotBarCount);
        slots[index] = value;
        ent.HotBarSlots = slots;
    }

    public static void WriteInventory(EntMutIdx ent, int index, ItemSlot value)
    {
        if (Read(ent.InventorySlots, index) == value)
            return;

        var slots = Ensure(ent.InventorySlots, InventoryCount);
        slots[index] = value;
        ent.InventorySlots = slots;
    }

    public static void WriteCraft(EntMutIdx ent, int index, ItemSlot value)
    {
        if (Read(ent.CraftSlots, index) == value)
            return;

        var slots = Ensure(ent.CraftSlots, CraftCount);
        slots[index] = value;
        ent.CraftSlots = slots;
    }

    public static void WriteArmor(EntMutIdx ent, int index, ItemSlot value)
    {
        if (Read(ent.ArmorSlots, index) == value)
            return;

        var slots = Ensure(ent.ArmorSlots, ArmorCount);
        slots[index] = value;
        ent.ArmorSlots = slots;
    }

    public static void WriteStationView(EntMutIdx ent, int index, ItemSlot value)
    {
        if (Read(ent.StationViewSlots, index) == value)
            return;

        var slots = Ensure(ent.StationViewSlots, DoubleChestCount);
        slots[index] = value;
        ent.StationViewSlots = slots;
    }

    public static ItemSlot[] Ensure(ItemSlot[]? existing, int length)
    {
        if (existing != null && existing.Length == length)
            return existing;

        var slots = new ItemSlot[length];
        existing?.AsSpan(0, Math.Min(existing.Length, length)).CopyTo(slots);
        return slots;
    }

    public static void CopyTo(ItemSlot[]? source, Span<ItemSlot> target)
    {
        if (source == null)
        {
            target.Clear();
            return;
        }

        int count = Math.Min(source.Length, target.Length);
        source.AsSpan(0, count).CopyTo(target);
        target[count..].Clear();
    }

    public static ItemSlot[] CopyFrom(ItemSlot[]? existing, ReadOnlySpan<ItemSlot> source)
    {
        var slots = existing != null && existing.Length == source.Length ? existing : new ItemSlot[source.Length];
        source.CopyTo(slots);
        return slots;
    }

    public static bool HasRoom(EntMutIdx player, ItemSlot stack) =>
        HasSlot(player.HotBarSlots, HotBarCount, stack) || HasSlot(player.InventorySlots, InventoryCount, stack);

    public static int Store(EntMutIdx player, ItemSlot stack)
    {
        int left = stack.Count;
        left = StorePass(player, InventoryContainer.HotBar, stack, left, false);
        left = StorePass(player, InventoryContainer.Inventory, stack, left, false);
        left = StorePass(player, InventoryContainer.HotBar, stack, left, true);
        left = StorePass(player, InventoryContainer.Inventory, stack, left, true);
        return left;
    }

    public static int Store(EntMutIdx player, ItemSlot stack, InventoryContainer destination)
    {
        int left = StorePass(player, destination, stack, stack.Count, false);
        return StorePass(player, destination, stack, left, true);
    }

    private static bool HasSlot(ItemSlot[]? slots, int count, ItemSlot stack)
    {
        for (int i = 0; i < count; i++)
        {
            if (Space(Read(slots, i), stack) > 0)
                return true;
        }

        return false;
    }

    private static int StorePass(EntMutIdx player, InventoryContainer container, ItemSlot stack, int left, bool empty)
    {
        if (left <= 0)
            return 0;

        bool hotBar = container == InventoryContainer.HotBar;
        int count = hotBar ? HotBarCount : InventoryCount;
        var existing = hotBar ? player.HotBarSlots : player.InventorySlots;
        ItemSlot[]? updated = null;

        for (int i = 0; i < count && left > 0; i++)
        {
            var slot = Read(updated ?? existing, i);

            if ((slot == default) != empty)
                continue;

            int room = Space(slot, stack);

            if (room <= 0)
                continue;

            updated ??= Ensure(existing, count);
            int move = Math.Min(left, room);
            updated[i] = stack.WithCount(slot.Count + move);
            left -= move;
        }

        if (updated != null)
        {
            if (hotBar)
                player.HotBarSlots = updated;
            else player.InventorySlots = updated;
        }

        return left;
    }
}
