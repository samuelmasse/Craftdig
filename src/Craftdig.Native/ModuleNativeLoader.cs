namespace Craftdig;

[ModuleLoader]
public class ModuleNativeLoader(ModuleNative m, ModuleWoods woods, ModuleMining mining, ModuleTools tools,
    ModuleEntsMut ents,
    ModuleCraftingRecipes recipes) : IModLoader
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
        LoadMining();
        Solid(m.ChestBlock, "Chest", 50);
        m.ChestBlock.Mutate().EffectiveTool(ToolKind.Axe).StationKind(StationKind.Chest).FuelTicks(300);
        Solid(m.FurnaceBlock, "Furnace", 105);
        Solid(m.BurningFurnaceBlock, "Burning Furnace", 105);
        m.FurnaceBlock.Mutate().StationKind(StationKind.Furnace).RequiredPickaxe(PickaxeTier.Wood).BurningVariant(m.BurningFurnaceBlock);
        m.BurningFurnaceBlock.Mutate().StationKind(StationKind.Furnace).ColdVariant(m.FurnaceBlock).LightEmission(13)
            .MaxStack(0).IsBuildable(false).RequiredPickaxe(PickaxeTier.Wood).BreakDrop(m.FurnaceBlock);
        m.CobblestoneBlock.Mutate().SmeltsInto(m.StoneBlock);
        Ring(m.PlankGroup, m.ChestBlock);
        Ring(m.CobblestoneBlock, m.FurnaceBlock);
    }

    private void Ring(Ent material, Ent result) =>
        recipes.AddShaped((3, 3), [material, material, material, material, default, material, material, material, material], result, 1);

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
        m.GrassBlock.Mutate().BreakDrop(m.DirtBlock).EffectiveTool(ToolKind.Shovel).TilledVariant(m.FarmlandBlock);
        Solid(m.DirtBlock, "Dirt", 12);
        m.DirtBlock.Mutate().EffectiveTool(ToolKind.Shovel).TilledVariant(m.FarmlandBlock);
        Solid(m.FarmlandBlock, "Farmland", 12);
        m.FarmlandBlock.Mutate().SupportsAttachments(false).BreakDrop(m.DirtBlock).EffectiveTool(ToolKind.Shovel)
            .IsBuildable(false).MaxStack(0);
        Solid(m.StoneBlock, "Stone", 45);
        Solid(m.CobblestoneBlock, "Cobblestone", 60);
        m.StoneBlock.Mutate().RequiredPickaxe(PickaxeTier.Wood).BreakDrop(m.CobblestoneBlock);
        m.CobblestoneBlock.Mutate().RequiredPickaxe(PickaxeTier.Wood);
        Solid(m.GlowstoneBlock, "Glowstone", 18);
        m.GlowstoneBlock.Mutate().LightEmission(LightLevel.Max);

        Solid(m.ScoriaBlock, "Scoria", 32);
        m.ScoriaBlock.Mutate().EffectiveTool(ToolKind.Pickaxe);
        Solid(m.BasaltBlock, "Basalt", 60);
        m.BasaltBlock.Mutate().EffectiveTool(ToolKind.Pickaxe);
        Solid(m.EmberstoneBlock, "Emberstone", 40);
        m.EmberstoneBlock.Mutate().EffectiveTool(ToolKind.Pickaxe).LightEmission(13);

        Solid(m.CloudLimestoneBlock, "Cloud Limestone", 36);
        m.CloudLimestoneBlock.Mutate().EffectiveTool(ToolKind.Pickaxe);
        Solid(m.CloudgrassBlock, "Cloudgrass", 12);
        m.CloudgrassBlock.Mutate().EffectiveTool(ToolKind.Shovel);
    }

    private void Wood(string name, Ent dimension, int treeWeight) =>
        Wood(name, dimension, treeWeight, name + " Log", name + " Leaves");

    private void Wood(string name, Ent dimension, int treeWeight, string logName, string leafName)
    {
        var wood = woods.Register(name, dimension, treeWeight);
        Solid(wood.Log, logName, 40);
        Solid(wood.Leaves, leafName, 6, lightOpacity: 1);
        wood.Leaves.Mutate().SupportsAttachments(false);
        Solid(wood.Planks, name + " Planks", 24);
        Solid(wood.CraftingTable, name + " Crafting Table", 30);
        wood.Log.Mutate().EffectiveTool(ToolKind.Axe).FuelTicks(300);
        wood.Planks.Mutate().EffectiveTool(ToolKind.Axe).IngredientGroup(m.PlankGroup).FuelTicks(300);
        wood.CraftingTable.Mutate().EffectiveTool(ToolKind.Axe).IsCraftingTable(true).FuelTicks(300);
        wood.Stick.Mutate().Name(name + " Stick").MaxStack(64).IngredientGroup(m.StickGroup).FuelTicks(100);
        recipes.AddShapeless([wood.Log], wood.Planks, 4);
        recipes.AddShaped((1, 2), [wood.Planks, m.PlankGroup], wood.Stick, 4);
        recipes.AddShaped((2, 2), [wood.Planks, m.PlankGroup, m.PlankGroup, m.PlankGroup], wood.CraftingTable, 1);
    }

    private void LoadMining()
    {
        var coal = Ore("Coal", "Coal", "Coal", PickaxeTier.Wood, 128, 12, 1.32f);
        var iron = Ore("Iron", "IronIngot", "Iron Ingot", PickaxeTier.Stone, 64, 7, 1.0f);
        var gold = Ore("Gold", "GoldIngot", "Gold Ingot", PickaxeTier.Iron, 32, 1, 0.94f);
        var redstone = Ore("Redstone", "RedstoneDust", "Redstone Dust", PickaxeTier.Iron, 16, 3, 0.97f);
        var diamond = Ore("Diamond", "Diamond", "Diamond", PickaxeTier.Iron, 16, 1, 0.71f);
        coal.Block.Mutate().BreakDrop(coal.Resource);
        coal.Resource.Mutate().FuelTicks(1600);
        LoadTorches(coal.Resource);
        iron.Block.Mutate().SmeltsInto(iron.Resource);
        gold.Block.Mutate().SmeltsInto(gold.Resource);
        redstone.Block.Mutate().BreakDrop(redstone.Resource).MinDropCount(4).MaxDropCount(5);
        diamond.Block.Mutate().BreakDrop(diamond.Resource);

        tools.Register("Wooden", "Wood", m.PlankGroup, PickaxeTier.Wood, 2, 33, 33);
        tools.Register("Stone", "Stone", m.CobblestoneBlock, PickaxeTier.Stone, 4, 65, 65);
        tools.Register("Iron", "Iron", iron.Resource, PickaxeTier.Iron, 6, 129, 129);
        tools.Register("Golden", "Gold", gold.Resource, PickaxeTier.Wood, 2, 33, 65);
        tools.Register("Diamond", "Diamond", diamond.Resource, PickaxeTier.Diamond, 8, 1025, 257);
    }

    private void LoadTorches(Ent coal)
    {
        var variants = new Dictionary<Vec3i, Ent>();
        Mount("Floor", (0, 0, 1));
        Mount("East", (1, 0, 0));
        Mount("West", (-1, 0, 0));
        Mount("North", (0, 1, 0));
        Mount("South", (0, -1, 0));
        m.TorchItem.Mutate().Name("Torch").MaxStack(64).IsBuildable(true).MountedVariants(variants);
        recipes.AddShaped((1, 2), [coal, m.StickGroup], m.TorchItem, 4);

        void Mount(string name, Vec3i normal)
        {
            var block = ents.GetOrAdd("Torch" + name + "Block");
            block.Mutate().Name("Torch").IsBlock(true).TorchMount(new(normal)).LightEmission(14)
                .BreakTicks(1).BreakDrop(m.TorchItem).MinDropCount(1).MaxDropCount(1);
            variants.Add(normal, block);
        }
    }

    private OreDeposit Ore(string name, string resource, string label, PickaxeTier tier, int ceiling, int attempts, float radius)
    {
        var ore = mining.Ore(name, resource, ceiling, attempts, radius);
        Solid(ore.Block, name + " Ore", 90);
        ore.Block.Mutate().RequiredPickaxe(tier);
        ore.Resource.Mutate().Name(label).MaxStack(64);
        return ore;
    }

    private void Solid(EntMut block, string name, int breakTicks) => Solid(block, name, breakTicks, LightLevel.Max);

    private void Solid(EntMut block, string name, int breakTicks, byte lightOpacity) => block.Mutate()
        .Name(name)
        .BreakTicks(breakTicks)
        .BreakDrop(block)
        .MinDropCount(1)
        .MaxDropCount(1)
        .MaxStack(64)
        .IsBlock(true)
        .IsSolid(true)
        .SupportsAttachments(true)
        .LightOpacity(lightOpacity)
        .IsBuildable(true);
}
