namespace Craftdig;

[ModuleLoader]
public class ModuleNativeLoader(ModuleNative m, ModuleWoods woods, ModuleCraftingRecipes recipes) : IModLoader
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
        Wood("Oak", m.OverworldDimension, 27);
        Wood("Birch", m.OverworldDimension, 13);
        Wood("Silverwood", m.AetherDimension, 1, "Silverwood", "Sun Leaves");
    }

    private void LoadGameModes()
    {
        m.SurvivalGameMode.Mutate()
            .IsGameMode(true)
            .Name("Survival")
            .Order(0);

        m.CreativeGameMode.Mutate()
            .IsGameMode(true)
            .GrantsCreativeAbilities(true)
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

        Solid(m.GrassBlock, "Grass", 12);
        m.GrassBlock.Mutate().BreakDrop(m.DirtBlock);
        Solid(m.DirtBlock, "Dirt", 12);
        Solid(m.StoneBlock, "Stone", 54);
        Solid(m.GlowstoneBlock, "Glowstone", 18);
        m.GlowstoneBlock.Mutate().LightEmission(LightLevel.Max);

        Solid(m.ScoriaBlock, "Scoria", 32);
        Solid(m.BasaltBlock, "Basalt", 60);
        Solid(m.EmberstoneBlock, "Emberstone", 40);
        m.EmberstoneBlock.Mutate().LightEmission(13);

        Solid(m.CloudLimestoneBlock, "Cloud Limestone", 36);
        Solid(m.CloudgrassBlock, "Cloudgrass", 12);
    }

    private void Wood(string name, Ent dimension, int treeWeight) =>
        Wood(name, dimension, treeWeight, name + " Log", name + " Leaves");

    private void Wood(string name, Ent dimension, int treeWeight, string logName, string leafName)
    {
        var wood = woods.Register(name, dimension, treeWeight);
        Solid(wood.Log, logName, 40);
        Solid(wood.Leaves, leafName, 6, lightOpacity: 1);
        Solid(wood.Planks, name + " Planks", 24);
        Solid(wood.CraftingTable, name + " Crafting Table", 30);
        wood.Planks.Mutate().IngredientGroup(m.PlankGroup);
        wood.CraftingTable.Mutate().IsCraftingTable(true);
        wood.Stick.Mutate().Name(name + " Stick").MaxStack(64);
        recipes.AddShapeless([wood.Log], wood.Planks, 4);
        recipes.AddShaped((1, 2), [wood.Planks, m.PlankGroup], wood.Stick, 4);
        recipes.AddShaped((2, 2), [wood.Planks, m.PlankGroup, m.PlankGroup, m.PlankGroup], wood.CraftingTable, 1);
    }

    private void Solid(EntMut block, string name, int breakTicks) => Solid(block, name, breakTicks, LightLevel.Max);

    private void Solid(EntMut block, string name, int breakTicks, byte lightOpacity) => block.Mutate()
        .Name(name)
        .BreakTicks(breakTicks)
        .BreakDrop(block)
        .MaxStack(64)
        .IsBlock(true)
        .IsSolid(true)
        .LightOpacity(lightOpacity)
        .IsBuildable(true);
}
