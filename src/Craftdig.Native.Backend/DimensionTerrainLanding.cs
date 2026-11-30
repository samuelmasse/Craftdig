namespace Craftdig;

[Dimension]
public class DimensionTerrainLanding(DimensionEnt dimension)
{
    private const int Radius = 5;

    private readonly Ent air = dimension.Air;
    private readonly Vec3i floor = dimension.Arrival.ToLoc() - (0, 0, 3);

    public Vec3i Floor => floor;

    public long DistanceTo(Vec2i column)
    {
        var delta = Vec2i64.Abs((Vec2i64)column - (Vec2i64)floor.Xy);
        return Math.Max(delta.X, delta.Y);
    }

    public bool Contains(Vec2i column) => DistanceTo(column) <= Radius;

    public void Place(Span<Ent> section, Vec3i origin, Ent floorBlock)
    {
        var center = (Vec3i64)floor - (Vec3i64)origin;
        var min = Vec3i64.Max(Vec3i64.Zero, center - (Radius, Radius, 4));
        var max = Vec3i64.Min(new Vec3i64(SectionMask), center + (Radius, Radius, 10));

        if (min.X > max.X || min.Y > max.Y || min.Z > max.Z)
            return;

        var start = (Vec3i)min;
        var end = (Vec3i)max;

        for (int z = start.Z; z <= end.Z; z++)
        {
            var block = z <= center.Z ? floorBlock : air;

            for (int y = start.Y; y <= end.Y; y++)
                section.Slice(new Vec3i(start.X, y, z).ToInnerIndex(), end.X - start.X + 1).Fill(block);
        }
    }
}
