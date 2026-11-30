namespace Craftdig;

public class SectionThreadSamples
{
    private const int Size = SectionSize + 2;
    private const int Volume = Size * Size * Size;

    private readonly Ent[] blocks = new Ent[Volume];
    private readonly LightLevels[] lights = new LightLevels[Volume];

    public Ent[] Blocks => blocks;
    public LightLevels[] Lights => lights;
}
