namespace Craftdig;

[Player]
public class PlayerMiningCracks(ModuleFaceAtlas atlas, DimensionBlocks blocks, PlayerBlockCubeMesher cubes)
{
    private readonly int[] textures = LoadTextures(atlas);

    public void Mesh(List<BlockVertex> vertices, EntMutIdx miner, Vec3d origin)
    {
        var loc = miner.MiningLocation;

        if (blocks.TryGet(loc, out var block) && block.IsSolid)
        {
            var center = (Vec3d)loc + new Vec3d(0.5);
            cubes.MeshOverlay(vertices, center, origin, block.Faces, 1.002f, textures[miner.CrackStage - 1]);
        }
    }

    private static int[] LoadTextures(ModuleFaceAtlas atlas)
    {
        var result = new int[MiningStages.Count];

        for (int i = 0; i < result.Length; i++)
            result[i] = atlas[$"MiningCrack{i + 1}"];

        return result;
    }
}
