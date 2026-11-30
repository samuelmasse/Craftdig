namespace Craftdig;

[Dimension]
public class DimensionStations(
    DimensionBlocks blocks,
    DimensionStationIndex index,
    DimensionEntStorage regions,
    DimensionItemDrops drops)
{
    public void Break(Vec3i loc, Ent block)
    {
        if (block.StationKind == StationKind.None)
            return;

        regions.EnsureLoaded(loc.Xy.ToCloc().ToRloc());

        if (!index.TryGet(loc, out var station))
            return;

        int count = SlotCount(station.StoredStation);
        var slots = station.StoredSlots;

        for (int i = 0; i < count; i++)
        {
            var stack = Slots.Read(slots, i);

            if (stack.Count > 0)
                drops.Spawn(stack, loc);
        }

        index.Dispose(station);
    }

    public bool CanPlaceChest(Vec3i loc) =>
        AdjacentChests(loc, out var other) switch
        {
            0 => true,
            1 => AdjacentChests(other, out _) == 0,
            _ => false,
        };

    public bool Read(EntMutIdx player, Vec3i loc, bool opening)
    {
        if (!blocks.TryGet(loc, out var block) || block.StationKind == StationKind.None)
            return false;

        if (!TryResolveLocations(loc, block.StationKind, out var firstLoc, out var secondLoc, out bool paired))
            return false;

        if (opening)
            EnsureStations(firstLoc, secondLoc, paired, block.StationKind);

        EntMutIdx second = default;

        if (!index.TryGet(firstLoc, out var first) || paired && !index.TryGet(secondLoc, out second))
            return false;

        Guid secondId = paired ? second.Id : Guid.Empty;

        if (!opening && (player.FirstStationId != first.Id || player.SecondStationId != secondId))
            return false;

        int totalSlots = paired ? Slots.DoubleChestCount : SlotCount(block.StationKind);

        if (opening)
            OpenSession(player, block.StationKind, loc, firstLoc, secondLoc, first.Id, secondId, totalSlots);

        ReadSlots(player, first, second, paired, totalSlots);

        if (block.StationKind == StationKind.Furnace)
            UpdateFurnaceGauges(player, first);

        return true;
    }

    public void Write(EntMutIdx player)
    {
        WriteSlots(player, index[player.FirstStationLocation], 0);

        if (player.SecondStationId != Guid.Empty)
            WriteSlots(player, index[player.SecondStationLocation], Slots.ChestCount);
    }

    private bool TryResolveLocations(Vec3i loc, StationKind kind, out Vec3i firstLoc, out Vec3i secondLoc, out bool paired)
    {
        firstLoc = loc;
        secondLoc = default;
        paired = false;

        if (kind != StationKind.Chest)
            return true;

        int adjacent = AdjacentChests(loc, out secondLoc);
        paired = adjacent == 1;

        if (adjacent is < 0 or > 1 || !CanOpenLid(loc) || paired && !CanOpenLid(secondLoc))
            return false;

        if (paired && (secondLoc.X < loc.X || secondLoc.Y < loc.Y))
            (firstLoc, secondLoc) = (secondLoc, loc);

        return true;
    }

    private void EnsureStations(Vec3i firstLoc, Vec3i secondLoc, bool paired, StationKind kind)
    {
        regions.EnsureLoaded(firstLoc.Xy.ToCloc().ToRloc());
        index.GetOrCreate(firstLoc, kind);

        if (paired)
        {
            regions.EnsureLoaded(secondLoc.Xy.ToCloc().ToRloc());
            index.GetOrCreate(secondLoc, kind);
        }
    }

    private void OpenSession(
        EntMutIdx player,
        StationKind kind,
        Vec3i loc,
        Vec3i firstLoc,
        Vec3i secondLoc,
        Guid firstId,
        Guid secondId,
        int totalSlots)
    {
        player.FirstStationId = firstId;
        player.SecondStationId = secondId;
        player.OpenStation = kind;
        player.OpenContainerLocation = loc;
        player.StationSlotCount = totalSlots;
        player.FirstStationLocation = firstLoc;
        player.SecondStationLocation = secondLoc;

        if (kind != StationKind.Furnace)
        {
            player.CookPercent = 0;
            player.FuelPercent = 0;
        }
    }

    private void ReadSlots(EntMutIdx player, EntMutIdx first, EntMutIdx second, bool paired, int totalSlots)
    {
        var view = Slots.Ensure(player.StationViewSlots, Slots.DoubleChestCount);
        int singleCount = SlotCount(first.StoredStation);
        bool changed = player.StationViewSlots == null;

        changed |= CopyToView(first.StoredSlots, view, 0, singleCount);

        if (paired)
            changed |= CopyToView(second.StoredSlots, view, Slots.ChestCount, Slots.ChestCount);

        for (int i = totalSlots; i < view.Length; i++)
        {
            if (view[i] != default)
            {
                view[i] = default;
                changed = true;
            }
        }

        if (changed)
            player.StationViewSlots = view;
    }

    private bool CopyToView(ItemSlot[]? source, ItemSlot[] view, int start, int count)
    {
        bool changed = false;

        for (int i = 0; i < count; i++)
        {
            var slot = Slots.Read(source, i);

            if (view[start + i] != slot)
            {
                view[start + i] = slot;
                changed = true;
            }
        }

        return changed;
    }

    private void WriteSlots(EntMutIdx player, EntMutIdx station, int start)
    {
        var view = player.StationViewSlots;
        int count = SlotCount(station.StoredStation);
        var existing = station.StoredSlots;
        ItemSlot[]? updated = null;

        for (int i = 0; i < count; i++)
        {
            var next = Slots.Read(view, start + i);
            var current = Slots.Read(existing, i);

            if (next == current)
                continue;

            if (station.StoredStation == StationKind.Furnace && i == Slots.FurnaceInput && next.Item != current.Item)
                station.CookTicks = 0;

            updated ??= Slots.Ensure(existing, count);
            updated[i] = next;
        }

        if (updated != null)
            station.StoredSlots = updated;
    }

    private void UpdateFurnaceGauges(EntMutIdx player, EntMutIdx furnace)
    {
        int fuel = furnace.BurnDuration == 0 ? 0 : (furnace.BurnRemaining * 100 + furnace.BurnDuration - 1) / furnace.BurnDuration;
        int progress = furnace.CookTicks * 100 / DimensionFurnaces.CookDuration;

        if (fuel != player.FuelPercent)
            player.FuelPercent = fuel;

        if (progress != player.CookPercent)
            player.CookPercent = progress;
    }

    private int AdjacentChests(Vec3i loc, out Vec3i other)
    {
        ReadOnlySpan<Vec3i> offsets = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0)];
        other = default;
        int count = 0;

        foreach (var offset in offsets)
        {
            var neighbor = loc + offset;

            if (!blocks.TryGet(neighbor, out var block))
                return -1;

            if (block.StationKind == StationKind.Chest)
            {
                count++;
                other = neighbor;
            }
        }

        return count;
    }

    private bool CanOpenLid(Vec3i loc) =>
        loc.Z == HeightSize - 1 || blocks.TryGet(loc + (0, 0, 1), out var above) && above.LightOpacity < LightLevel.Max;

    private int SlotCount(StationKind kind) => kind == StationKind.Furnace ? Slots.FurnaceCount : Slots.ChestCount;
}
