namespace Craftdig;

[ModuleLoader]
public class ModuleNativeFrontendLoader(ModuleNative m, ModuleWoods woods, ModuleFaceAtlas atlas, ModuleFaceTextures textures) : IModLoader
{
    public void Load()
    {
        Faces(m.DirtBlock, "Dirt");
        Faces(m.GrassBlock, "GrassSide", "Grass", "Dirt");
        Faces(m.StoneBlock, "Stone");
        Faces(m.GlowstoneBlock, "Glowstone");
        Faces(m.ScoriaBlock, "Scoria");
        Faces(m.BasaltBlock, "Basalt");
        Faces(m.EmberstoneBlock, "Emberstone");
        Faces(m.CloudLimestoneBlock, "CloudLimestone");
        Faces(m.CloudgrassBlock, "CloudgrassSide", "Cloudgrass", "CloudLimestone");

        foreach (var wood in woods.All)
            Wood(wood);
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

    private void Faces(EntMut item, FaceImage all) => Faces(item, all, all, all);

    private void Faces(EntMut item, FaceImage side, FaceImage top, FaceImage bottom)
    {
        item.Faces = new(atlas[side]) { Top = atlas[top], Bottom = atlas[bottom] };
        item.ItemTexture = textures[side];
    }
}
