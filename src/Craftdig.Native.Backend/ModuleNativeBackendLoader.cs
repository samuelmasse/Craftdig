namespace Craftdig;

[ModuleLoader]
public class ModuleNativeBackendLoader(ModuleNative m) : IModLoader
{
    public void Load()
    {
        m.OverworldDimension.Mutate()
            .TerrainGeneratorType(typeof(DimensionNativeTerrainGenerator))
            .BiomeGeneraetorType(typeof(DimensionNativeBiomeGenerator));
    }
}
