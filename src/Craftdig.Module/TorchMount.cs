namespace Craftdig;

public class TorchMount
{
    public const float Radius = 1f / 16;
    public Vec3i Normal { get; }
    public Vec3 Foot { get; }
    public Vec3 Tip { get; }
    public Box3 Bounds { get; }

    public TorchMount(Vec3i normal)
    {
        Normal = normal;
        var horizontal = new Vec3((Vec2)normal.Xy, 0);
        Foot = new Vec3(0.5f, 0.5f, normal.Z == 0 ? 0.25f : 0) - horizontal * (0.5f - Radius);
        Tip = Foot + horizontal * 0.25f + new Vec3(0, 0, 10f / 16);
        var margin = new Vec3(0.1f, 0.1f, 0);
        Bounds = new(Vec3.Max(Vec3.Zero, Vec3.Min(Foot, Tip) - margin), Vec3.Min(Vec3.One, Vec3.Max(Foot, Tip) + margin));
    }
}
