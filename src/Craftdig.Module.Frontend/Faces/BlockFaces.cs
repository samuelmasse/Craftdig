namespace Craftdig;

public readonly record struct BlockFaces(int Front, int Back, int Top, int Bottom, int Left, int Right)
{
    public BlockFaces(int all) : this(all, all, all, all, all, all) { }
}
