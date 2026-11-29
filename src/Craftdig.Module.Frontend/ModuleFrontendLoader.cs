namespace Craftdig;

[ModuleLoader]
public class ModuleFrontendLoader(ModuleEntsMut ents, ModuleFaceAtlas atlas, ModuleFaceTextures textures)
{
    public void Run()
    {
        foreach (var ent in ents.Span)
        {
            if (ent.IsFace)
                ents[ent.ModuleName].Mutate()
                    .FaceIndex(atlas[ent.FaceFile])
                    .FaceTexture(textures[ent.FaceFile]);
        }
    }
}
