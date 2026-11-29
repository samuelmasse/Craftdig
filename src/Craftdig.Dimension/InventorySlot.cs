namespace Craftdig;

public readonly record struct InventorySlot(InventoryContainer Container, int Index)
{
    private const int HotBarStart = Slots.InventoryCount;
    private const int CraftStart = HotBarStart + Slots.HotBarCount;
    private const int ArmorStart = CraftStart + Slots.CraftCount;
    private const int StationStart = ArmorStart + Slots.ArmorCount;
    public const int Count = StationStart + Slots.DoubleChestCount;

    public UInt128 Bit => UInt128.One << (Container switch
    {
        InventoryContainer.Inventory => Index,
        InventoryContainer.HotBar => HotBarStart + Index,
        InventoryContainer.Craft => CraftStart + Index,
        InventoryContainer.Armor => ArmorStart + Index,
        InventoryContainer.Station => StationStart + Index,
        _ => throw new ArgumentOutOfRangeException(),
    });

    public static InventorySlot FromBit(int index) => index switch
    {
        < HotBarStart => new(InventoryContainer.Inventory, index),
        < CraftStart => new(InventoryContainer.HotBar, index - HotBarStart),
        < ArmorStart => new(InventoryContainer.Craft, index - CraftStart),
        < StationStart => new(InventoryContainer.Armor, index - ArmorStart),
        _ => new(InventoryContainer.Station, index - StationStart),
    };

    public SlotArray? Resolve(IEntMut player) => Container switch
    {
        InventoryContainer.Inventory when (uint)Index < Slots.InventoryCount => player.InventorySlots,
        InventoryContainer.HotBar when (uint)Index < Slots.HotBarCount => player.HotBarSlots,
        InventoryContainer.Craft when (uint)Index < player.CraftGridSize * player.CraftGridSize => player.CraftSlots,
        InventoryContainer.Armor when (uint)Index < Slots.ArmorCount && player.CraftGridSize == 2 => player.ArmorSlots,
        InventoryContainer.Station when (uint)Index < player.StationSlotCount => player.StationSlots,
        _ => null,
    };

    public bool Allows(IEntMut player, Ent item)
    {
        if (Container != InventoryContainer.Station || player.OpenStation != StationKind.Furnace || item == default)
            return true;

        return Index switch
        {
            Slots.FurnaceInput => item.SmeltsInto != default,
            Slots.FurnaceFuel => item.FuelTicks > 0,
            _ => false,
        };
    }
}
