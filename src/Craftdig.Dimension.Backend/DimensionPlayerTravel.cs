namespace Craftdig;

[Dimension]
public class DimensionPlayerTravel(
    Log log,
    DimensionEnt dimension,
    DimensionChunks chunks,
    DimensionPlayerIndex players,
    DimensionEntIndex index,
    DimensionEntRegionStates regions,
    DimensionIndexedComponents saved,
    WorldComponentWriters writers,
    DimensionPlayerRecords records,
    DimensionBlocks blocks,
    DimensionPlayerSpawn spawn)
{
    public bool ArrivalLoaded => chunks.Contains(dimension.Arrival.ToLoc().Xy.ToCloc());

    public bool TryCreateBody(EntMutIdx source, out EntMutIdx player)
    {
        player = default;
        var landing = FindLanding(source.HitBox);
        if (landing == null)
        {
            log.Warn("No safe arrival near {0} in {1}", dimension.Arrival, dimension.Name);
            return false;
        }

        regions.EnsureLoaded(landing.Value.ToLoc().Xy.ToCloc().ToRloc());

        if (index.Contains(source.Id))
            throw new InvalidDataException($"Player ID {source.Id} is already in use in {dimension.Name}.");

        var profile = source.WorldPlayer;
        player = players.Create(source.Id);
        player.WorldPlayer = profile;

        foreach (var component in saved.Indices)
        {
            var writer = writers[component];

            if (writer.Has(source))
                writer.Copy(source, player);
        }

        player.IsPlayer = true;
        player.Position = landing.Value;
        player.Velocity = default;
        spawn.Prepare(player);
        records.Commit(player);
        profile.WorldDimension = dimension;
        return true;
    }

    private Vec3d? FindLanding(Box3d hitBox)
    {
        var origin = dimension.Arrival.ToLoc();
        for (int radius = 0; radius <= 4; radius++)
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                    if ((Math.Abs(dx) == radius || Math.Abs(dy) == radius) &&
                        FindFloor(origin + (dx, dy, 0)) is { } floor)
                        return new Vec3d(floor.X + 0.5, floor.Y + 0.5, floor.Z + 1.01 - hitBox.Min.Z);

        return null;
    }

    private Vec3i? FindFloor(Vec3i origin)
    {
        // Begin below the authored arrival, then wrap to find a clear floor above player edits.
        int start = Math.Clamp(origin.Z - 2, 0, HeightSize - 1);
        for (int offset = 0; offset < HeightSize; offset++)
        {
            int z = (start - offset + HeightSize) % HeightSize;
            var floor = new Vec3i(origin.X, origin.Y, z);
            if (blocks.TryGet(floor, out var ground) && ground.IsSolid &&
                blocks.TryGet(floor + (0, 0, 1), out var feet) && !feet.IsSolid &&
                blocks.TryGet(floor + (0, 0, 2), out var head) && !head.IsSolid)
                return floor;
        }
        return null;
    }
}
