namespace Craftdig;

[Dimension]
public class DimensionStations(DimensionBlocks blocks, DimensionStationIndex index, DimensionEntRegionStates regions,
    DimensionItemDrops drops)
{
    public void Break(Vec3i loc, Ent block)
    {
        if (block.StationKind == StationKind.None)
            return;

        regions.EnsureLoaded(loc.Xy.ToCloc().ToRloc());

        if (!index.TryGet(loc, out var station))
            return;

        int count = station.StoredStation == StationKind.Chest ? Slots.ChestCount : Slots.FurnaceCount;
        var slots = station.StoredSlots;

        for (int i = 0; i < count; i++)
        {
            var stack = slots[i];

            if (stack.Count > 0)
                drops.Spawn(stack.Item, loc, stack.Count);
        }

        index.Remove(station);
    }

    public bool CanPlaceChest(Vec3i loc) =>
        AdjacentChests(loc, out var other) switch
        {
            0 => true,
            1 => AdjacentChests(other, out _) == 0,
            _ => false,
        };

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

    public bool Read(EntMutIdx player, Vec3i loc, bool opening)
    {
        if (!blocks.TryGet(loc, out var block) || block.StationKind == StationKind.None)
            return false;

        Vec3i firstLoc = loc;
        Vec3i other = default;
        bool paired = false;

        if (block.StationKind == StationKind.Chest)
        {
            int adjacent = AdjacentChests(loc, out other);
            paired = adjacent == 1;

            if (adjacent is < 0 or > 1 || !CanOpenLid(loc) || paired && !CanOpenLid(other))
                return false;

            if (paired && (other.X < loc.X || other.Y < loc.Y))
                (firstLoc, other) = (other, loc);
        }

        if (opening)
        {
            regions.EnsureLoaded(firstLoc.Xy.ToCloc().ToRloc());
            index.GetOrCreate(firstLoc, block.StationKind);

            if (paired)
            {
                regions.EnsureLoaded(other.Xy.ToCloc().ToRloc());
                index.GetOrCreate(other, block.StationKind);
            }
        }

        EntPtrIdx second = default;

        if (!index.TryGet(firstLoc, out var first) || paired && !index.TryGet(other, out second))
            return false;

        Guid secondId = paired ? second.Id : Guid.Empty;

        if (!opening && (player.FirstStationId != first.Id || player.SecondStationId != secondId))
            return false;

        if (opening)
        {
            player.FirstStationId = first.Id;
            player.SecondStationId = secondId;
            player.OpenStation = block.StationKind;
            player.CraftTableLocation = loc;
            int singleCount = block.StationKind == StationKind.Furnace ? Slots.FurnaceCount : Slots.ChestCount;
            player.StationSlotCount = paired ? Slots.DoubleChestCount : singleCount;
            player.FirstStationLocation = firstLoc;
            player.SecondStationLocation = other;
        }

        CopySlots(player, first, 0, false);

        if (paired)
            CopySlots(player, second, Slots.ChestCount, false);

        if (block.StationKind == StationKind.Furnace)
        {
            int fuel = first.BurnDuration == 0 ? 0 : (first.BurnRemaining * 100 + first.BurnDuration - 1) / first.BurnDuration;
            int progress = first.CookTicks * 100 / DimensionFurnaces.CookDuration;

            if (fuel != player.FuelPercent)
                player.FuelPercent = fuel;

            if (progress != player.CookPercent)
                player.CookPercent = progress;
        }

        return true;
    }

    public void Write(EntMutIdx player)
    {
        CopySlots(player, index[player.FirstStationLocation], 0, true);

        if (player.SecondStationId != Guid.Empty)
            CopySlots(player, index[player.SecondStationLocation], Slots.ChestCount, true);
    }

    private static void CopySlots(EntMutIdx player, EntPtrIdx station, int start, bool write)
    {
        var view = player.StationSlots;
        var stored = station.StoredSlots;
        int count = station.StoredStation == StationKind.Furnace ? Slots.FurnaceCount : Slots.ChestCount;

        for (int i = 0; i < count; i++)
        {
            if (write)
            {
                var next = view[start + i];

                if (station.StoredStation == StationKind.Furnace && i == Slots.FurnaceInput && next.Item != stored[i].Item)
                    station.CookTicks = 0;

                stored[i] = next;
            }
            else view[start + i] = stored[i];
        }
    }
}
