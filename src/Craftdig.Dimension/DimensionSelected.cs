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
            if (blocks.TryGet(nloc, out var block) && block.IsSolid)
                return new(nloc, nnormal);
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

    private double FirstBoundary(double origin, int cell, int direction, double delta) =>
        direction == 0 ? double.PositiveInfinity : (direction > 0 ? cell + 1 - origin : origin - cell) * delta;
}
