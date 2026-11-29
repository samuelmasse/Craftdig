namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct InventoryOperation(
    InventoryActionKind Kind,
    InventoryContainer Container,
    byte Slot,
    InventoryClick Click,
    int ModuleIndex = 0,
    Vec3i Location = default,
    Vec3 Direction = default,
    UInt128 SlotMask = default,
    byte HotBarSlot = 0)
{
    public static InventoryOperation OpenInventory() => new(InventoryActionKind.OpenInventory, default, 0, default);
    public static InventoryOperation OpenTable(Vec3i loc, Vec3 direction) =>
        new(InventoryActionKind.OpenTable, default, 0, default, Location: loc, Direction: direction);
    public static InventoryOperation OpenStation(Vec3i loc, Vec3 direction) =>
        new(InventoryActionKind.OpenStation, default, 0, default, Location: loc, Direction: direction);
    public static InventoryOperation CloseCrafting() => new(InventoryActionKind.CloseCrafting, default, 0, default);
    public static InventoryOperation TakeResult() => new(InventoryActionKind.TakeResult, default, 0, default);

    public static InventoryOperation DropCursor(InventoryClick click) => new(InventoryActionKind.DropCursor, default, 0, click);

    public static InventoryOperation CraftToHotBar(int index) =>
        new(InventoryActionKind.CraftToHotBar, default, 0, default, HotBarSlot: (byte)index);

    public static InventoryOperation Distribute(UInt128 mask, InventoryClick click, int item) =>
        new(InventoryActionKind.Distribute, default, 0, click, item, SlotMask: mask);

    public static InventoryOperation Gather(int item) => new(InventoryActionKind.Gather, default, 0, default, item);
    public static InventoryOperation QuickCraft() => new(InventoryActionKind.QuickCraft, default, 0, default);

    public static InventoryOperation SwapHotBar(InventorySlot source, int hotBar) =>
        new(InventoryActionKind.SwapHotBar, source.Container, (byte)source.Index, default, HotBarSlot: (byte)hotBar);

    public static InventoryOperation ClickSlot(
        InventoryContainer container,
        int slot,
        InventoryClick click) =>
        new(InventoryActionKind.Click, container, (byte)slot, click, 0);

    public static InventoryOperation ClickCreative(int moduleIndex, InventoryClick click) =>
        new(InventoryActionKind.CreativeClick, default, 0, click, moduleIndex);

    public static InventoryOperation SelectHotBar(int slot) =>
        new(InventoryActionKind.SelectHotBar, default, (byte)slot, default, 0);
}
