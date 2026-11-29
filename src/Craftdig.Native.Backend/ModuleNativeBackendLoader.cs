namespace Craftdig;

[ModuleLoader]
public class ModuleNativeBackendLoader(ModuleNative m) : IModLoader
{
    public void Load()
    {
        m.OverworldDimension.Mutate()
            .TerrainGeneratorType(typeof(DimensionOverworldTerrainGenerator))
            .BiomeGeneratorType(typeof(DimensionOverworldBiomeGenerator));

        m.NetherDimension.Mutate()
            .TerrainGeneratorType(typeof(DimensionNetherTerrainGenerator))
            .BiomeGeneratorType(typeof(DimensionNetherBiomeGenerator));

        m.AetherDimension.Mutate()
            .TerrainGeneratorType(typeof(DimensionAetherTerrainGenerator))
            .BiomeGeneratorType(typeof(DimensionAetherBiomeGenerator));
    }
}
