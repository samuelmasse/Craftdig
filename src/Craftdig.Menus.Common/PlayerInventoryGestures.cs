namespace Craftdig;

[Player]
public class PlayerInventoryGestures(
    RootUi ui,
    RootMouse mouse,
    RootKeyboard keyboard,
    PlayerEnt player,
    PlayerInventoryActions actions,
    WorldModuleIndices modules)
{
    private readonly Dictionary<EntMut, InventorySlot> slots = [];
    private EntMut resultSlot;
    private Drag? drag;
    private InventorySlot? lastPickup;
    private long pickupTime;

    private class Drag(InventorySlot start, InventoryClick click, Ent item, Vec2 position)
    {
        public InventorySlot Start => start;
        public InventoryClick Click => click;
        public Ent Item => item;
        public Vec2 Position = position;
        public UInt128 Mask;
        public bool Moved;
        public InventoryDistribution Spread => new(Mask, Click);
    }

    public void Clear()
    {
        resultSlot = default;
        slots.Clear();
        Cancel();
    }

    public void Cancel()
    {
        drag = null;
        lastPickup = null;
    }

    public void Bind(EntMut square, InventorySlot address)
    {
        slots.Add(square, address);
        square.Mutate()
            .GetSlotValueF(() => Display(address))
            .InventoryClickF(click => Press(address, click));
    }

    public ItemSlot Cursor
    {
        get
        {
            var cursor = player.Offhand;

            if (drag is not { } painting || painting.Mask == 0 || cursor.Item != painting.Item)
                return cursor;

            int remaining = cursor.Count;

            for (var bits = painting.Mask; bits != 0; bits &= bits - 1)
            {
                var address = InventorySlot.FromBit((int)UInt128.TrailingZeroCount(bits));
                remaining -= painting.Spread.Addition(cursor, Read(address));
            }

            return remaining <= 0 ? default : new(cursor.Item, remaining);
        }
    }

    private ItemSlot Read(InventorySlot address) => address.Resolve(player)?[address.Index] ?? default;

    private ItemSlot Display(InventorySlot address)
    {
        var slot = Read(address);
        var cursor = player.Offhand;

        if (drag == null || (drag.Mask & address.Bit) == 0 || cursor.Item != drag.Item)
            return slot;

        int add = drag.Spread.Addition(cursor, slot);
        return add > 0 ? new(cursor.Item, slot.Count + add) : slot;
    }

    private bool Shift => keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);

    public void BindResult(EntMut square)
    {
        resultSlot = square;
        square.Mutate().InventoryClickF(Result);
    }

    private void Result(InventoryClick click)
    {
        if (click is not (InventoryClick.Primary or InventoryClick.Secondary))
            return;

        Cancel();
        actions.Submit(Shift ? InventoryOperation.QuickCraft() : InventoryOperation.TakeResult());
    }

    private void Press(InventorySlot address, InventoryClick click)
    {
        if (click is InventoryClick.DropOne or InventoryClick.DropStack || Shift)
        {
            Cancel();
            var action = click is InventoryClick.Primary or InventoryClick.Secondary ? InventoryClick.QuickMove : click;
            actions.Submit(InventoryOperation.ClickSlot(address.Container, address.Index, action));
            return;
        }

        if (drag != null)
            return;

        var cursor = player.Offhand;
        long now = Environment.TickCount64;
        bool gather = click == InventoryClick.Primary && lastPickup == address && now - pickupTime <= 500;
        lastPickup = null;

        if (gather && cursor != default)
        {
            actions.Submit(InventoryOperation.Gather(modules[cursor.Item]));
            return;
        }

        if (cursor == default)
        {
            actions.Submit(InventoryOperation.ClickSlot(address.Container, address.Index, click));

            if (click == InventoryClick.Primary && player.Offhand != default)
            {
                lastPickup = address;
                pickupTime = now;
            }
            return;
        }

        drag = new(address, click, cursor.Item, ui.Mouse.Position);
        Visit(drag, address);
    }

    public void Update()
    {
        var node = ui.Mouse.Hovered.SlotFV.Resolve();
        bool overSlot = slots.TryGetValue(node, out var hovered);

        if (drag == null)
        {
            if (overSlot || resultSlot != default && node == resultSlot)
                HotBarKeys(overSlot ? hovered : null);

            return;
        }

        var painting = drag;

        if (player.Offhand.Item != painting.Item || player.Offhand.Count < painting.Spread.Count)
        {
            Cancel();
            return;
        }

        if (ui.Mouse.Position != painting.Position)
            Sweep(painting, ui.Mouse.Position);

        if (overSlot)
            Visit(painting, hovered);

        bool down = painting.Click == InventoryClick.Primary ? mouse.IsMainDown() : mouse.IsSecondaryDown();

        if (down)
            return;

        drag = null;

        if (!painting.Moved && overSlot && hovered == painting.Start)
            actions.Submit(InventoryOperation.ClickSlot(hovered.Container, hovered.Index, painting.Click));
        else if (painting.Mask != 0)
            actions.Submit(InventoryOperation.Distribute(painting.Mask, painting.Click, modules[painting.Item]));
    }

    private void Sweep(Drag painting, Vec2 position)
    {
        // A frame can cross several slots. Visit them in pointer order, even with a nearly empty stack.
        var ray = new Ray3(new Vec3(painting.Position, 0), new Vec3(position - painting.Position, 0));
        painting.Position = position;
        Span<float> distances = stackalloc float[InventorySlot.Count];
        Span<InventorySlot> hits = stackalloc InventorySlot[InventorySlot.Count];
        int count = 0;

        foreach (var (square, address) in slots)
        {
            var bounds = new Box3(new Vec3(square.PositionR, -1), new Vec3(square.PositionR + square.SizeR, 1));

            if (!ray.TryIntersect(bounds, out float entry) || entry > 1)
                continue;

            distances[count] = entry;
            hits[count++] = address;
        }

        distances[..count].Sort(hits[..count]);

        foreach (var address in hits[..count])
            Visit(painting, address);
    }

    private void Visit(Drag painting, InventorySlot address)
    {
        if (address != painting.Start)
            painting.Moved = true;

        if ((painting.Mask & address.Bit) != 0 || painting.Spread.Count >= player.Offhand.Count)
            return;

        if (address.Allows(player, painting.Item) && Slots.Space(Read(address), painting.Item) > 0)
            painting.Mask |= address.Bit;
    }

    private void HotBarKeys(InventorySlot? hovered)
    {
        for (int i = 0; i < Slots.HotBarCount; i++)
        {
            if (keyboard.IsKeyPressed(Keys.D1 + i))
            {
                lastPickup = null;
                actions.Submit(hovered is { } source ? InventoryOperation.SwapHotBar(source, i) : InventoryOperation.CraftToHotBar(i));
                return;
            }
        }
    }
}
