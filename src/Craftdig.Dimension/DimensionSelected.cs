namespace Craftdig;

[Dimension]
public class DimensionSelected(DimensionBlocks blocks, DimensionPlayerBag playerBag)
{
    private long time = 1;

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

    public void Tick()
    {
        foreach (var player in playerBag.Ents)
        {
            if (!player.IsRemote)
                Tick(player);
        }

        time++;
    }

    public BlockSelection? Select(Vec3d origin, Vec3d lookAt, double reach)
    {
        if (lookAt == default)
            return null;

        lookAt = lookAt.Normalized;
        Vec3i dir = (Math.Sign(lookAt.X), Math.Sign(lookAt.Y), Math.Sign(lookAt.Z));
        Vec3d dt = Vec3d.Abs((1 / lookAt.X, 1 / lookAt.Y, 1 / lookAt.Z));
        var loc = origin.ToLoc();
        Vec3d next = new(
            FirstBoundary(origin.X, loc.X, dir.X, dt.X),
            FirstBoundary(origin.Y, loc.Y, dir.Y, dt.Y),
            FirstBoundary(origin.Z, loc.Z, dir.Z, dt.Z));
        Vec3i normal = default;

        for (int step = 0; step < 1024; step++)
        {
            if (TryHit(loc, normal, origin, lookAt, reach) is { } hit)
                return hit;

            if (Math.Min(next.X, Math.Min(next.Y, next.Z)) > reach)
                return null;

            Advance(dir, dt, ref next, ref loc, out normal);
        }

        return null;
    }

    private void Tick(EntMutIdx player)
    {
        player.BlockSelectionPosition = player.Position;
        player.BlockSelection = null;
    }

    private BlockSelection? TryHit(Vec3i loc, Vec3i normal, Vec3d origin, Vec3d lookAt, double reach)
    {
        if (!blocks.TryGet(loc, out var block))
            return null;

        if (block.IsSolid)
            return new(loc, normal, new(Vec3.Zero, Vec3.One));

        if (block.Attachment is { } attachment)
            return HitBounds(loc, attachment.Bounds, origin, lookAt, reach);

        return null;
    }

    private void Advance(Vec3i dir, Vec3d dt, ref Vec3d next, ref Vec3i loc, out Vec3i normal)
    {
        if (next.X < next.Y && next.X < next.Z)
        {
            next.X += dt.X;
            loc.X += dir.X;
            normal = (-dir.X, 0, 0);
        }
        else if (next.Y < next.Z)
        {
            next.Y += dt.Y;
            loc.Y += dir.Y;
            normal = (0, -dir.Y, 0);
        }
        else
        {
            next.Z += dt.Z;
            loc.Z += dir.Z;
            normal = (0, 0, -dir.Z);
        }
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
