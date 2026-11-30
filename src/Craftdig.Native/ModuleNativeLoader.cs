namespace Craftdig;

[ModuleLoader]
public class ModuleNativeLoader(
    ModuleEntsMut ents,
    ModuleCraftingRecipes recipes,
    ModuleNative m,
    ModuleWoods woods,
    ModuleMining mining,
    ModuleTools tools) : IModLoader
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
        m.FurnaceBlock.Mutate().StationKind(StationKind.Furnace).EffectiveTool(ToolKind.Pickaxe)
            .RequiredPickaxe(PickaxeTier.Wood).BurningVariant(m.BurningFurnaceBlock);
        m.BurningFurnaceBlock.Mutate().StationKind(StationKind.Furnace).ColdVariant(m.FurnaceBlock).LightEmission(13)
            .MaxStack(0).IsBuildable(false).EffectiveTool(ToolKind.Pickaxe).RequiredPickaxe(PickaxeTier.Wood)
            .BreakDrop(m.FurnaceBlock);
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
        Solid(m.BedrockBlock, "Bedrock", 0);
        m.BedrockBlock.Mutate().BreakDrop(default);
        Solid(m.CobblestoneBlock, "Cobblestone", 60);
        m.StoneBlock.Mutate().EffectiveTool(ToolKind.Pickaxe).RequiredPickaxe(PickaxeTier.Wood).BreakDrop(m.CobblestoneBlock);
        m.CobblestoneBlock.Mutate().EffectiveTool(ToolKind.Pickaxe).RequiredPickaxe(PickaxeTier.Wood);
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
        var log = ents.GetOrAdd(name + "LogBlock");
        var leaves = ents.GetOrAdd(name + "LeavesBlock");
        var planks = ents.GetOrAdd(name + "PlanksBlock");
        var stick = ents.GetOrAdd(name + "StickItem");
        var craftingTable = ents.GetOrAdd(name + "CraftingTableBlock");
        Solid(log, logName, 40);
        Solid(leaves, leafName, 6, lightOpacity: 1);
        leaves.Mutate().SupportsAttachments(false);
        Solid(planks, name + " Planks", 24);
        Solid(craftingTable, name + " Crafting Table", 30);
        log.Mutate().EffectiveTool(ToolKind.Axe).FuelTicks(300);
        planks.Mutate().EffectiveTool(ToolKind.Axe).IngredientGroup(m.PlankGroup).FuelTicks(300);
        craftingTable.Mutate().EffectiveTool(ToolKind.Axe).IsCraftingTable(true).FuelTicks(300);
        stick.Mutate().Name(name + " Stick").MaxStack(64).IngredientGroup(m.StickGroup).FuelTicks(100);
        recipes.AddShapeless([log], planks, 4);
        recipes.AddShaped((1, 2), [planks, m.PlankGroup], stick, 4);
        recipes.AddShaped((2, 2), [planks, m.PlankGroup, m.PlankGroup, m.PlankGroup], craftingTable, 1);
        woods.Add(new(name, dimension, treeWeight, log, leaves, planks, stick, craftingTable));
    }

    private void LoadMining()
    {
        var (coalBlock, coal) = Ore("Coal", "Coal", "Coal", PickaxeTier.Wood, 128, 12, 1.32f);
        var (ironBlock, iron) = Ore("Iron", "IronIngot", "Iron Ingot", PickaxeTier.Stone, 64, 7, 1.0f);
        var (goldBlock, gold) = Ore("Gold", "GoldIngot", "Gold Ingot", PickaxeTier.Iron, 32, 1, 0.94f);
        var (redstoneBlock, redstone) = Ore("Redstone", "RedstoneDust", "Redstone Dust", PickaxeTier.Iron, 16, 3, 0.97f);
        var (diamondBlock, diamond) = Ore("Diamond", "Diamond", "Diamond", PickaxeTier.Iron, 16, 1, 0.71f);
        coalBlock.Mutate().BreakDrop(coal);
        coal.Mutate().FuelTicks(1600);
        LoadTorches(coal);
        ironBlock.Mutate().SmeltsInto(iron);
        goldBlock.Mutate().SmeltsInto(gold);
        redstoneBlock.Mutate().BreakDrop(redstone).MinDropCount(4).MaxDropCount(5);
        diamondBlock.Mutate().BreakDrop(diamond);

        ToolSet("Wooden", m.PlankGroup, PickaxeTier.Wood, 2, 33, 33);
        ToolSet("Stone", m.CobblestoneBlock, PickaxeTier.Stone, 4, 65, 65);
        ToolSet("Iron", iron, PickaxeTier.Iron, 6, 129, 129);
        ToolSet("Golden", gold, PickaxeTier.Wood, 2, 33, 65);
        ToolSet("Diamond", diamond, PickaxeTier.Diamond, 8, 1025, 257);
    }

    private void ToolSet(string material, Ent head, PickaxeTier tier, int speed, int durability, int hoeDurability)
    {
        var stick = m.StickGroup;
        var pick = Tool(ToolKind.Pickaxe, speed, durability);
        pick.PickaxeTier = tier;
        recipes.AddShaped((3, 3), [head, head, head, default, stick, default, default, stick, default], pick, 1);
        recipes.AddShaped((2, 3), [head, head, head, stick, default, stick], Tool(ToolKind.Axe, speed, durability), 1, true);
        recipes.AddShaped((1, 3), [head, stick, stick], Tool(ToolKind.Shovel, speed, durability), 1);
        recipes.AddShaped((2, 3), [head, head, default, stick, default, stick], Tool(ToolKind.Hoe, 1, hoeDurability), 1, true);
        recipes.AddShaped((1, 3), [head, head, stick], Tool(ToolKind.Sword, 1.5f, durability), 1);

        EntMut Tool(ToolKind kind, float miningSpeed, int uses)
        {
            var item = ents.GetOrAdd(material + kind + "Item");
            item.Mutate().Name(material + " " + kind).ToolKind(kind).MiningSpeed(miningSpeed).Durability(uses).MaxStack(1);
            tools.Add(new(material, item));
            return item;
        }
    }

    private void LoadTorches(Ent coal)
    {
        var variants = new BlockAttachmentVariants(
            Mount("Floor", (0, 0, 1)),
            default,
            Mount("East", (1, 0, 0)),
            Mount("West", (-1, 0, 0)),
            Mount("North", (0, 1, 0)),
            Mount("South", (0, -1, 0)));
        m.TorchItem.Mutate().Name("Torch").MaxStack(64).IsBuildable(true).AttachmentVariants(variants);
        recipes.AddShaped((1, 2), [coal, m.StickGroup], m.TorchItem, 4);

        Ent Mount(string name, Vec3i normal)
        {
            var block = ents.GetOrAdd("Torch" + name + "Block");
            block.Mutate().Name("Torch").IsBlock(true).Attachment(new(normal, TorchBounds(normal))).LightEmission(14)
                .BreakTicks(1).BreakDrop(m.TorchItem).MinDropCount(1).MaxDropCount(1);
            return block;
        }
    }

    private Box3 TorchBounds(Vec3i normal)
    {
        const float radius = 1f / 16;
        var horizontal = new Vec3((Vec2)normal.Xy, 0);
        var foot = new Vec3(0.5f, 0.5f, normal.Z == 0 ? 0.25f : 0) - horizontal * (0.5f - radius);
        var tip = foot + horizontal * 0.25f + new Vec3(0, 0, 10f / 16);
        var margin = new Vec3(0.1f, 0.1f, 0);
        return new(Vec3.Max(Vec3.Zero, Vec3.Min(foot, tip) - margin), Vec3.Min(Vec3.One, Vec3.Max(foot, tip) + margin));
    }

    private (EntMut Block, EntMut Resource) Ore(string name, string resource, string label, PickaxeTier tier,
        int ceiling, int attempts, float radius)
    {
        var block = ents.GetOrAdd(name + "OreBlock");
        var item = ents.GetOrAdd(resource + "Item");
        Solid(block, name + " Ore", 90);
        block.Mutate().EffectiveTool(ToolKind.Pickaxe).RequiredPickaxe(tier);
        item.Mutate().Name(label).MaxStack(64);
        mining.Add(new(name, m.OverworldDimension, block, item, ceiling, attempts, radius));
        return (block, item);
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
