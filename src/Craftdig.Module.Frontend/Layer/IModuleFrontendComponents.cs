namespace Craftdig;

[Components]
public interface IModuleFrontendComponents
{
    BlockFaces Faces { get; set; }
    Texture2D? ItemTexture { get; set; }
    BlockItemIcon? BlockItemIcon { get; set; }
}
