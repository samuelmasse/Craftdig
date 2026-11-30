namespace Craftdig;

[Player]
public class PlayerInventoryGestures(
    RootUi ui,
    RootMouse mouse,
    RootKeyboard keyboard,
    WorldModuleIndices modules,
    PlayerEnt player,
    IPlayerInventoryActions actions)
{
    private readonly Dictionary<EntMut, InventorySlot> slots = [];
    private GestureState state;

    public ItemSlot Cursor
    {
        get
        {
            var cursor = player.Offhand;

            if (!state.Dragging || state.Drag.Mask == 0 || cursor.Item != state.Drag.Item)
                return cursor;

            int remaining = cursor.Count;

            for (var bits = state.Drag.Mask; bits != 0; bits &= bits - 1)
            {
                var address = InventorySlot.FromBit((int)UInt128.TrailingZeroCount(bits));
                remaining -= state.Drag.Spread.Addition(cursor, Read(address));
            }

            return cursor.WithCount(remaining);
        }
    }

    private bool Shift => keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);

    public void Clear()
    {
        state.ResultSlot = default;
        slots.Clear();
        Cancel();
    }

    public void Cancel()
    {
        state.Dragging = false;
        state.Drag = default;
        state.LastPickup = null;
    }

    public void Bind(EntMut square, InventorySlot address)
    {
        slots.Add(square, address);
        square.Mutate()
            .GetSlotValueF(() => Display(address))
            .InventoryClickF(click => Press(address, click));
    }

    public void BindResult(EntMut square)
    {
        state.ResultSlot = square;
        square.Mutate().InventoryClickF(Result);
    }

    public void Update()
    {
        var node = ui.Mouse.Hovered.SlotFV.Resolve();
        bool overSlot = slots.TryGetValue(node, out var hovered);

        if (!state.Dragging)
        {
            if (overSlot || state.ResultSlot != default && node == state.ResultSlot)
                HotBarKeys(overSlot ? hovered : null);

            return;
        }

        if (player.Offhand.Item != state.Drag.Item || player.Offhand.Count < state.Drag.Spread.Count)
        {
            Cancel();
            return;
        }

        if (ui.Mouse.Position != state.Drag.Position)
            Sweep(ui.Mouse.Position);

        if (overSlot)
            Visit(hovered);

        bool down = state.Drag.Click == InventoryClick.Primary ? mouse.IsMainDown() : mouse.IsSecondaryDown();

        if (down)
            return;

        var finished = state.Drag;
        state.Dragging = false;
        state.Drag = default;

        if (!finished.Moved && overSlot && hovered == finished.Start)
            actions.Submit(InventoryOperation.ClickSlot(hovered.Container, hovered.Index, finished.Click));
        else if (finished.Mask != 0)
            actions.Submit(InventoryOperation.Distribute(finished.Mask, finished.Click, modules[finished.Item]));
    }

    private ItemSlot Read(InventorySlot address) => address.Read(player);

    private ItemSlot Display(InventorySlot address)
    {
        var slot = Read(address);
        var cursor = player.Offhand;

        if (!state.Dragging || (state.Drag.Mask & address.Bit) == 0 || cursor.Item != state.Drag.Item)
            return slot;

        int add = state.Drag.Spread.Addition(cursor, slot);
        return add > 0 ? cursor.WithCount(slot.Count + add) : slot;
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

        if (state.Dragging)
            return;

        var cursor = player.Offhand;
        long now = Environment.TickCount64;
        bool gather = click == InventoryClick.Primary && state.LastPickup == address && now - state.PickupTime <= 500;
        state.LastPickup = null;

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
                state.LastPickup = address;
                state.PickupTime = now;
            }

            return;
        }

        state.Dragging = true;
        state.Drag = new(address, click, cursor.Item, ui.Mouse.Position);
        Visit(address);
    }

    private void Sweep(Vec2 position)
    {
        // A frame can cross several slots. Visit them in pointer order, even with a nearly empty stack.
        var ray = new Ray3(new Vec3(state.Drag.Position, 0), new Vec3(position - state.Drag.Position, 0));
        state.Drag.Position = position;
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
            Visit(address);
    }

    private void Visit(InventorySlot address)
    {
        if (address != state.Drag.Start)
            state.Drag.Moved = true;

        if ((state.Drag.Mask & address.Bit) != 0 || state.Drag.Spread.Count >= player.Offhand.Count)
            return;

        if (address.Allows(player, state.Drag.Item) && Slots.Space(Read(address), player.Offhand) > 0)
            state.Drag.Mask |= address.Bit;
    }

    private void HotBarKeys(InventorySlot? hovered)
    {
        for (int i = 0; i < Slots.HotBarCount; i++)
        {
            if (keyboard.IsKeyPressed(Keys.D1 + i))
            {
                state.LastPickup = null;
                actions.Submit(hovered is { } source ? InventoryOperation.SwapHotBar(source, i) : InventoryOperation.CraftToHotBar(i));
                return;
            }
        }
    }

    private struct Drag(InventorySlot start, InventoryClick click, Ent item, Vec2 position)
    {
        public InventorySlot Start = start;
        public InventoryClick Click = click;
        public Ent Item = item;
        public Vec2 Position = position;
        public UInt128 Mask;
        public bool Moved;

        public readonly InventoryDistribution Spread => new(Mask, Click);
    }

    private struct GestureState
    {
        public EntMut ResultSlot;
        public Drag Drag;
        public bool Dragging;
        public InventorySlot? LastPickup;
        public long PickupTime;
    }
}
