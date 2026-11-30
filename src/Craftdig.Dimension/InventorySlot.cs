namespace Craftdig;

public readonly record struct InventorySlot(InventoryContainer Container, int Index)
{
    public const int Count = StationStart + Slots.DoubleChestCount;

    private const int HotBarStart = Slots.InventoryCount;
    private const int CraftStart = HotBarStart + Slots.HotBarCount;
    private const int ArmorStart = CraftStart + Slots.CraftCount;
    private const int StationStart = ArmorStart + Slots.ArmorCount;

    public UInt128 Bit => UInt128.One << (Container switch
    {
        InventoryContainer.Inventory => Index,
        InventoryContainer.HotBar => HotBarStart + Index,
        InventoryContainer.Craft => CraftStart + Index,
        InventoryContainer.Armor => ArmorStart + Index,
        InventoryContainer.Station => StationStart + Index,
        _ => throw new ArgumentOutOfRangeException(),
    });

    public bool IsValid(EntMutIdx player) => Container switch
    {
        InventoryContainer.Inventory => (uint)Index < Slots.InventoryCount,
        InventoryContainer.HotBar => (uint)Index < Slots.HotBarCount,
        InventoryContainer.Craft => (uint)Index < player.CraftGridSize * player.CraftGridSize,
        InventoryContainer.Armor => (uint)Index < Slots.ArmorCount && player.CraftGridSize == 2,
        InventoryContainer.Station => (uint)Index < player.StationSlotCount,
        _ => false,
    };

    public ItemSlot Read(EntMutIdx player) => IsValid(player) ? Slots.Read(player, Container, Index) : default;

    public void Write(EntMutIdx player, ItemSlot value) => Slots.Write(player, Container, Index, value);

    public bool Allows(EntMutIdx player, Ent item)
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

    public static InventorySlot FromBit(int index) => index switch
    {
        < HotBarStart => new(InventoryContainer.Inventory, index),
        < CraftStart => new(InventoryContainer.HotBar, index - HotBarStart),
        < ArmorStart => new(InventoryContainer.Craft, index - CraftStart),
        < StationStart => new(InventoryContainer.Armor, index - ArmorStart),
        _ => new(InventoryContainer.Station, index - StationStart),
    };
}
