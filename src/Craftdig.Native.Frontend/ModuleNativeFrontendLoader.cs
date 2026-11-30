namespace Craftdig;

[ModuleLoader]
public class ModuleNativeFrontendLoader(
    ModuleEntsMut ents,
    ModuleFaceAtlas atlas,
    ModuleNative m,
    ModuleWoods woods,
    ModuleMining mining,
    ModuleTools tools) : IModLoader
{
    public void Load()
    {
        Faces(m.DirtBlock, "Dirt");
        Faces(m.FarmlandBlock, "Dirt", "Mining/Farmland", "Dirt");
        Faces(m.GrassBlock, "GrassSide", "Grass", "Dirt");
        Faces(m.StoneBlock, "Stone");
        Faces(m.BedrockBlock, "Mining/Bedrock");
        Faces(m.CobblestoneBlock, "Mining/Cobblestone");
        Station(m.ChestBlock, "ChestFront", "ChestSide", "ChestLid");
        Station(m.FurnaceBlock, "FurnaceFront", "Cobblestone", "Cobblestone");
        Station(m.BurningFurnaceBlock, "FurnaceLit", "Cobblestone", "Cobblestone");
        Faces(m.GlowstoneBlock, "Glowstone");
        Faces(m.TorchItem, "Torch");

        foreach (var block in m.TorchItem.AttachmentVariants!.Value)
            ents[block.ModuleName].Mutate().Faces(m.TorchItem.Faces);

        Faces(m.ScoriaBlock, "Scoria");
        Faces(m.BasaltBlock, "Basalt");
        Faces(m.EmberstoneBlock, "Emberstone");
        Faces(m.CloudLimestoneBlock, "CloudLimestone");
        Faces(m.CloudgrassBlock, "CloudgrassSide", "Cloudgrass", "CloudLimestone");

        foreach (var wood in woods.All)
            Wood(wood);

        foreach (var ore in mining.Ores)
        {
            string palette = $"Mining/{ore.Name}Palette";
            string depositPalette = ore.Name == "Iron" ? "Mining/IronOrePalette" : palette;
            Faces(ore.Block, new FaceImage("Mining/Ore", depositPalette, "Stone"));
            FaceImage item = ore.Block.BreakDrop == ore.Block ? new FaceImage("Mining/Ingot", palette) : $"Mining/{ore.Name}";
            Faces(ore.Resource, item);
        }

        foreach (var tool in tools.All)
        {
            string palette = ToolPalette(tool.Material);
            Faces(tool.Item, new FaceImage($"Mining/{tool.Item.ToolKind}Head", $"Mining/{palette}Palette", "Mining/ToolHandle"));
        }
    }

    private string ToolPalette(string material) => material switch
    {
        "Wooden" => "Wood",
        "Golden" => "Gold",
        _ => material,
    };

    private void Station(EntMut block, string front, string side, string top)
    {
        Faces(block, "Mining/" + side, "Mining/" + top, "Mining/" + top);
        FaceImage face = "Mining/" + front;
        block.Faces = block.Faces with { Front = atlas[face] };
    }

    private void Wood(WoodFamily wood)
    {
        string directory = $"Wood/{wood.Name}/";
        string end = directory + "End";
        string palette = directory + "Palette";
        var planks = new FaceImage("Wood/Planks", palette);
        Faces(wood.Log, directory + "Log", end, end);
        Faces(wood.Leaves, directory + "Leaves");
        Faces(wood.Planks, planks);
        Faces(wood.Stick, new FaceImage("Wood/Stick", palette));
        Faces(wood.CraftingTable, new("Wood/Table", palette), new("Wood/TableTop", palette), planks);
    }

    private void Faces(Ent item, FaceImage all) => Faces(ents[item.ModuleName], all, all, all);

    private void Faces(Ent item, FaceImage side, FaceImage top, FaceImage bottom) =>
        Faces(ents[item.ModuleName], side, top, bottom);

    private void Faces(EntMut item, FaceImage all) => Faces(item, all, all, all);

    private void Faces(EntMut item, FaceImage side, FaceImage top, FaceImage bottom)
    {
        item.Faces = new(atlas[side]) { Top = atlas[top], Bottom = atlas[bottom] };
    }
}
