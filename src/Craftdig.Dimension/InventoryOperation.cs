namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct InventoryOperation(
    InventoryActionKind Kind,
    InventoryContainer Container,
    byte Slot,
    byte HotBarSlot,
    InventoryClick Click,
    int ModuleIndex,
    InventoryTarget Target,
    UInt128 SlotMask)
{
    public static InventoryOperation OpenInventory() =>
        new(InventoryActionKind.OpenInventory, default, 0, 0, default, 0, default, default);

    public static InventoryOperation OpenTable(Vec3i loc, Vec3 direction) =>
        new(InventoryActionKind.OpenTable, default, 0, 0, default, 0, new(loc, direction), default);

    public static InventoryOperation OpenStation(Vec3i loc, Vec3 direction) =>
        new(InventoryActionKind.OpenStation, default, 0, 0, default, 0, new(loc, direction), default);

    public static InventoryOperation CloseContainer() =>
        new(InventoryActionKind.CloseContainer, default, 0, 0, default, 0, default, default);

    public static InventoryOperation TakeResult() =>
        new(InventoryActionKind.TakeResult, default, 0, 0, default, 0, default, default);

    public static InventoryOperation DropCursor(InventoryClick click) =>
        new(InventoryActionKind.DropCursor, default, 0, 0, click, 0, default, default);

    public static InventoryOperation CraftToHotBar(int index) =>
        new(InventoryActionKind.CraftToHotBar, default, 0, (byte)index, default, 0, default, default);

    public static InventoryOperation Distribute(UInt128 mask, InventoryClick click, int item) =>
        new(InventoryActionKind.Distribute, default, 0, 0, click, item, default, mask);

    public static InventoryOperation Gather(int item) =>
        new(InventoryActionKind.Gather, default, 0, 0, default, item, default, default);

    public static InventoryOperation QuickCraft() =>
        new(InventoryActionKind.QuickCraft, default, 0, 0, default, 0, default, default);

    public static InventoryOperation SwapHotBar(InventorySlot source, int hotBar) =>
        new(InventoryActionKind.SwapHotBar, source.Container, (byte)source.Index, (byte)hotBar, default, 0, default, default);

    public static InventoryOperation ClickSlot(InventoryContainer container, int slot, InventoryClick click) =>
        new(InventoryActionKind.Click, container, (byte)slot, 0, click, 0, default, default);

    public static InventoryOperation ClickCreative(int moduleIndex, InventoryClick click) =>
        new(InventoryActionKind.CreativeClick, default, 0, 0, click, moduleIndex, default, default);

    public static InventoryOperation SelectHotBar(int slot) =>
        new(InventoryActionKind.SelectHotBar, default, (byte)slot, 0, default, 0, default, default);
}
