namespace Craftdig;

[ModuleLoader]
public class ModuleNativeLoader(ModuleNative m, ModuleCraftingRecipes recipes) : IModLoader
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
        Solid(m.OakLogBlock, "Oak Log", 40);
        Solid(m.BirchLogBlock, "Birch Log", 40);
        Leaves(m.OakLeavesBlock, "Oak Leaves");
        Leaves(m.BirchLeavesBlock, "Birch Leaves");
        Wood("Oak", m.OakLogBlock, m.OakPlanksBlock, m.OakStickItem, m.OakCraftingTableBlock);
        Wood("Birch", m.BirchLogBlock, m.BirchPlanksBlock, m.BirchStickItem, m.BirchCraftingTableBlock);
        Wood("Silverwood", m.SilverwoodBlock, m.SilverwoodPlanksBlock, m.SilverwoodStickItem, m.SilverwoodCraftingTableBlock);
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
        Solid(m.SilverwoodBlock, "Silverwood", 40);
        Leaves(m.SunLeavesBlock, "Sun Leaves");
    }

    private void Wood(string name, Ent log, EntMut planks, EntMut stick, EntMut table)
    {
        Solid(planks, $"{name} Planks", 24);
        Solid(table, $"{name} Crafting Table", 30);
        planks.IngredientGroup = m.PlankGroup;
        table.IsCraftingTable = true;
        stick.Mutate().Name($"{name} Stick").MaxStack(64);
        recipes.AddShapeless([log], planks, 4);
        recipes.AddShaped((1, 2), [planks, m.PlankGroup], stick, 4);
        recipes.AddShaped((2, 2), [planks, m.PlankGroup, m.PlankGroup, m.PlankGroup], table, 1);
    }

    private void Leaves(EntMut block, string name) => Solid(block, name, 6, lightOpacity: 1);

    private void Solid(EntMut block, string name, int breakTicks, byte lightOpacity = LightLevel.Max) => block.Mutate()
        .Name(name)
        .BreakTicks(breakTicks)
        .BreakDrop(block)
        .MaxStack(64)
        .IsBlock(true)
        .IsSolid(true)
        .LightOpacity(lightOpacity)
        .IsBuildable(true);
}
