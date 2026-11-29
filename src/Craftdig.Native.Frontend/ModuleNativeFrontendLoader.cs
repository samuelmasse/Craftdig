namespace Craftdig;

[ModuleLoader]
public class ModuleNativeFrontendLoader(ModuleNative m) : IModLoader
{
    public void Load()
    {
        var dirt = Face(m.DirtFace, "Dirt");
        m.DirtBlock.Mutate().Faces(new(dirt));
        m.GrassBlock.Mutate().Faces(new(Face(m.GrassSideFace, "GrassSide")) { Top = Face(m.GrassFace, "Grass"), Bottom = dirt });
        m.StoneBlock.Mutate().Faces(new(Face(m.StoneFace, "Stone")));
        m.GlowstoneBlock.Mutate().Faces(new(Face(m.GlowstoneFace, "Glowstone")));

        m.ScoriaBlock.Mutate().Faces(new(Face(m.ScoriaFace, "Scoria")));
        m.BasaltBlock.Mutate().Faces(new(Face(m.BasaltFace, "Basalt")));
        m.EmberstoneBlock.Mutate().Faces(new(Face(m.EmberstoneFace, "Emberstone")));

        var limestone = Face(m.CloudLimestoneFace, "CloudLimestone");
        m.CloudLimestoneBlock.Mutate().Faces(new(limestone));
        m.CloudgrassBlock.Mutate().Faces(new(Face(m.CloudgrassSideFace, "CloudgrassSide"))
        {
            Top = Face(m.CloudgrassFace, "Cloudgrass"),
            Bottom = limestone
        });
        var end = Face(m.SilverwoodEndFace, "SilverwoodEnd");
        m.SilverwoodBlock.Mutate().Faces(new(Face(m.SilverwoodFace, "Silverwood")) { Top = end, Bottom = end });
        m.SunLeavesBlock.Mutate().Faces(new(Face(m.SunLeavesFace, "SunLeaves")));
        Log(m.OakLogBlock, m.OakLogFace, m.OakEndFace, "Oak");
        Log(m.BirchLogBlock, m.BirchLogFace, m.BirchEndFace, "Birch");
        m.OakLeavesBlock.Mutate().Faces(new(Face(m.OakLeavesFace, "OakLeaves")));
        m.BirchLeavesBlock.Mutate().Faces(new(Face(m.BirchLeavesFace, "BirchLeaves")));
        m.OakStickItem.Mutate().Faces(new(Face(m.OakStickFace, "OakStick")));
        m.BirchStickItem.Mutate().Faces(new(Face(m.BirchStickFace, "BirchStick")));
        m.SilverwoodStickItem.Mutate().Faces(new(Face(m.SilverwoodStickFace, "SilverwoodStick")));
        Wood("Oak", m.OakPlanksBlock, m.OakPlanksFace, m.OakCraftingTableBlock, m.OakTableFace, m.OakTableTopFace);
        Wood("Birch", m.BirchPlanksBlock, m.BirchPlanksFace, m.BirchCraftingTableBlock, m.BirchTableFace, m.BirchTableTopFace);
        Wood("Silverwood", m.SilverwoodPlanksBlock, m.SilverwoodPlanksFace,
            m.SilverwoodCraftingTableBlock, m.SilverwoodTableFace, m.SilverwoodTableTopFace);
    }

    private void Log(EntMut log, EntMut bark, EntMut end, string name)
    {
        var cap = Face(end, name + "End");
        log.Mutate().Faces(new(Face(bark, name + "Log")) { Top = cap, Bottom = cap });
    }

    private void Wood(string name, EntMut planks, EntMut plankFace, EntMut table, EntMut side, EntMut top)
    {
        var board = Face(plankFace, name + "Planks");
        planks.Mutate().Faces(new(board));
        table.Mutate().Faces(new(Face(side, name + "Table")) { Top = Face(top, name + "TableTop"), Bottom = board });
    }

    private Ent Face(EntMut face, string file)
    {
        face.IsFace = true;
        face.FaceFile = file;
        return face;
    }
}
