namespace Craftdig;

[ModuleLoader]
public class ModuleNativeLoader(ModuleNative m) : IModLoader
{
    public void Load()
    {
        m.OverworldDimension.Mutate()
            .IsDimension(true)
            .Name("Overworld")
            .IsPlayerStart(true)
            .NextDevDimension(m.NetherDimension)
            .Arrival((15, 0, 120))
            .HasSkyLight(true)
            .Air(m.AirBlock);

        m.NetherDimension.Mutate()
            .IsDimension(true)
            .Name("Nether")
            .Arrival((8.5, 8.5, 67))
            .NextDevDimension(m.AetherDimension)
            .Air(m.AirBlock);

        m.AetherDimension.Mutate()
            .IsDimension(true)
            .Name("Aether")
            .Arrival((8.5, 8.5, 67))
            .NextDevDimension(m.OverworldDimension)
            .HasSkyLight(true)
            .Air(m.AirBlock);

        LoadGameModes();
        LoadDifficulties();
        LoadBlocks();
    }

    private void LoadGameModes()
    {
        m.SurvivalGameMode.Mutate()
            .IsGameMode(true)
            .Name("Survival")
            .Order(0);

        m.CreativeGameMode.Mutate()
            .IsGameMode(true)
            .Name("Creative")
            .Order(1);

        m.HardcoreGameMode.Mutate()
            .IsGameMode(true)
            .Name("Hardcore")
            .Order(2)
            .LockedDifficulty(m.HardDifficulty);
    }

    private void LoadDifficulties()
    {
        m.NormalDifficulty.Mutate()
            .IsDifficulty(true)
            .Name("Normal")
            .Order(0);

        m.HardDifficulty.Mutate()
            .IsDifficulty(true)
            .Name("Hard")
            .Order(1);

        m.PeacefulDifficulty.Mutate()
            .IsDifficulty(true)
            .Name("Peaceful")
            .Order(2);

        m.EasyDifficulty.Mutate()
            .IsDifficulty(true)
            .Name("Easy")
            .Order(3);
    }

    private void LoadBlocks()
    {
        m.AirBlock.Mutate()
            .Name("Air")
            .IsBlock(true);

        Solid(m.GrassBlock, "Grass");
        Solid(m.DirtBlock, "Dirt");
        Solid(m.StoneBlock, "Stone");
        Solid(m.GlowstoneBlock, "Glowstone");
        m.GlowstoneBlock.Mutate().LightEmission(LightLevel.Max);

        Solid(m.ScoriaBlock, "Scoria");
        Solid(m.BasaltBlock, "Basalt");
        Solid(m.EmberstoneBlock, "Emberstone");
        m.EmberstoneBlock.Mutate().LightEmission(13);

        Solid(m.CloudLimestoneBlock, "Cloud Limestone");
        Solid(m.CloudgrassBlock, "Cloudgrass");
        Solid(m.SilverwoodBlock, "Silverwood");
        Solid(m.SunLeavesBlock, "Sun Leaves");
    }

    private void Solid(EntMut block, string name) => block.Mutate()
        .Name(name)
        .MaxStack(64)
        .IsBlock(true)
        .IsSolid(true)
        .LightOpacity(LightLevel.Max)
        .IsBuildable(true);
}
