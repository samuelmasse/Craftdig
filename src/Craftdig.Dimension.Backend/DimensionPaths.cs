namespace Craftdig;

[Dimension]
public class DimensionPaths(WorldPaths paths, DimensionEnt dimension)
{
    private readonly string regions = Path.Join(paths.Regions, dimension.Name);
    private readonly string ents = Path.Join(paths.Ents, dimension.Name);

    public string Regions => regions;
    public string Ents => ents;
}
