namespace Craftdig;

public readonly record struct InventorySlot(InventoryContainer Container, int Index)
{
    private const int HotBarStart = Slots.InventoryCount;
    private const int CraftStart = HotBarStart + Slots.HotBarCount;
    private const int ArmorStart = CraftStart + Slots.CraftCount;
    public const int Count = ArmorStart + Slots.ArmorCount;

    public ulong Bit => 1UL << (Container switch
    {
        InventoryContainer.Inventory => Index,
        InventoryContainer.HotBar => HotBarStart + Index,
        InventoryContainer.Craft => CraftStart + Index,
        InventoryContainer.Armor => ArmorStart + Index,
        _ => throw new ArgumentOutOfRangeException(),
    });

    public static InventorySlot FromBit(int index) => index switch
    {
        < HotBarStart => new(InventoryContainer.Inventory, index),
        < CraftStart => new(InventoryContainer.HotBar, index - HotBarStart),
        < ArmorStart => new(InventoryContainer.Craft, index - CraftStart),
        _ => new(InventoryContainer.Armor, index - ArmorStart),
    };

    public SlotArray? Resolve(IEntMut player) => Container switch
    {
        InventoryContainer.Inventory when (uint)Index < Slots.InventoryCount => player.InventorySlots,
        InventoryContainer.HotBar when (uint)Index < Slots.HotBarCount => player.HotBarSlots,
        InventoryContainer.Craft when (uint)Index < player.CraftGridSize * player.CraftGridSize => player.CraftSlots,
        InventoryContainer.Armor when (uint)Index < Slots.ArmorCount && player.CraftGridSize == 2 => player.ArmorSlots,
        _ => null,
    };
}
