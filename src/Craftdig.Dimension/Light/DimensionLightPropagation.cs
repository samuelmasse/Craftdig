namespace Craftdig;

[Dimension]
public class DimensionLightPropagation
{
    public const int DirectionCount = 6;

    public Vec3i Direction(int index) => index switch
    {
        0 => (1, 0, 0),
        1 => (-1, 0, 0),
        2 => (0, 1, 0),
        3 => (0, -1, 0),
        4 => (0, 0, 1),
        _ => (0, 0, -1),
    };

    public byte Contribution(LightChannel channel, byte source, byte opacity, int fromZ, int toZ)
    {
        if (source == 0)
            return 0;

        int loss = opacity;

        if (channel != LightChannel.Sky || source != LightLevel.Max || toZ != fromZ - 1)
            loss = Math.Max(1, loss);

        return loss >= source ? (byte)0 : (byte)(source - loss);
    }
}
