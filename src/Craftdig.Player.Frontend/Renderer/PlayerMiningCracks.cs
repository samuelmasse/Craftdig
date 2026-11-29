namespace Craftdig;

[Player]
public class PlayerMiningCracks(ModuleFaceAtlas atlas, DimensionBlocks blocks, PlayerBlockCubeMesher cubes)
{
    private readonly int[] textures = Enumerable.Range(1, MiningStages.Count).Select(i => atlas[$"MiningCrack{i}"]).ToArray();

    public void Mesh(List<BlockVertex> vertices, EntMutIdx miner, Vec3d origin)
    {
        var loc = miner.MiningLocation;
        if (blocks.TryGet(loc, out var block) && block.IsSolid)
        {
            var center = (Vec3d)loc + new Vec3d(0.5);
            cubes.Mesh(vertices, center, origin, block.Faces, 1.002f, textures[miner.CrackStage - 1]);
        }
    }
}
