namespace Craftdig;

[Dimension]
public class DimensionSelected(DimensionBlocks blocks, DimensionPlayerBag playerBag)
{
    private long time;

    public void Tick()
    {
        foreach (var player in playerBag.Ents)
            if (!player.IsRemote)
                Tick(player);

        time++;
    }

    private void Tick(EntMutIdx player)
    {
        player.BlockSelectionPosition = player.Position;
        player.BlockSelection = null;
    }

    public BlockSelection? this[EntMutIdx player]
    {
        get
        {
            if (player.BlockSelectionLastComputed != time)
            {
                player.BlockSelection = Select(player.BlockSelectionPosition, player.LookAt, player.IsCreativePlayer ? 1024 : 5);
                player.BlockSelectionLastComputed = time;
            }

            return player.BlockSelection;
        }
    }

    public BlockSelection? Select(Vec3d origin, Vec3d lookAt, double reach)
    {
        if (lookAt == default)
            return null;
        lookAt = lookAt.Normalized;
        Vec3i dir = (Math.Sign(lookAt.X), Math.Sign(lookAt.Y), Math.Sign(lookAt.Z));
        Vec3d dt = Vec3d.Abs((1 / lookAt.X, 1 / lookAt.Y, 1 / lookAt.Z));

        var nloc = origin.ToLoc();

        Vec3d ni = new(
            FirstBoundary(origin.X, nloc.X, dir.X, dt.X),
            FirstBoundary(origin.Y, nloc.Y, dir.Y, dt.Y),
            FirstBoundary(origin.Z, nloc.Z, dir.Z, dt.Z)
        );

        Vec3i nnormal = default;

        for (int step = 0; step < 1024; step++)
        {
            if (blocks.TryGet(nloc, out var block))
            {
                if (block.IsSolid)
                    return new(nloc, nnormal, new(Vec3.Zero, Vec3.One));

                if (block.TorchMount is { } mount && HitBounds(nloc, mount.Bounds, origin, lookAt, reach) is { } hit)
                    return hit;
            }

            if (Math.Min(ni.X, Math.Min(ni.Y, ni.Z)) > reach)
                return null;

            if (ni.X < ni.Y && ni.X < ni.Z)
            {
                ni.X += dt.X;
                nloc.X += dir.X;
                nnormal = (-dir.X, 0, 0);
            }
            else if (ni.Y < ni.Z)
            {
                ni.Y += dt.Y;
                nloc.Y += dir.Y;
                nnormal = (0, -dir.Y, 0);
            }
            else
            {
                ni.Z += dt.Z;
                nloc.Z += dir.Z;
                nnormal = (0, 0, -dir.Z);
            }
        }

        return null;
    }

    private static BlockSelection? HitBounds(Vec3i loc, Box3 bounds, Vec3d origin, Vec3d direction, double reach)
    {
        var ray = new Ray3d(origin - loc, direction);
        var box = new Box3d(bounds.Min, bounds.Max);

        if (!ray.TryIntersect(box, out double distance) || distance > reach)
            return null;

        var relative = (ray.PointAt(distance) - box.Center) / box.HalfSize;
        var axis = Vec3d.Abs(relative);
        Vec3i normal;

        if (axis.X >= axis.Y && axis.X >= axis.Z)
            normal = (Math.Sign(relative.X), 0, 0);
        else if (axis.Y >= axis.Z)
            normal = (0, Math.Sign(relative.Y), 0);
        else normal = (0, 0, Math.Sign(relative.Z));

        return new(loc, normal, bounds);
    }

    private double FirstBoundary(double origin, int cell, int direction, double delta) =>
        direction == 0 ? double.PositiveInfinity : (direction > 0 ? cell + 1 - origin : origin - cell) * delta;
}
