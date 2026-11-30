namespace Craftdig;

[Module]
public class ModuleTerrainLoadingHost(
    RootBackbuffer backbuffer,
    AppMenuVisibility visibility,
    AppTerrainLoadingMenu terrainLoadingMenu,
    ModuleMainBackgroundMenu mainBackgroundMenu)
{
    public EntMut Mount(TerrainLoadWindow window, Func<Vec2i, TerrainChunkLoadingState> chunkState)
    {
        Node(visibility.Root, out var menus)
            .StackRootV(menus);
        PushMenu(menus, root => terrainLoadingMenu.Create(root, window, chunkState), mainBackgroundMenu.Create);
        return menus;
    }

    public void Unmount(EntMut menus) => NodesRemove(visibility.Root, menus);

    public void ClearBackbuffer() => backbuffer.Clear();
}
