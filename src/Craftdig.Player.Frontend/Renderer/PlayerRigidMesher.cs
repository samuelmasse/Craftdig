namespace Craftdig;

[Player]
public class PlayerRigidMesher(
    WorldTick tick,
    DimensionRemoteInterpolation remoteInterpolation,
    DimensionChunkRigids chunkRigids,
    PlayerDroppedItemMesher droppedItems,
    PlayerMiningCracks cracks,
    PlayerBodyMesher playerBodyMesher,
    PlayerBlockParticleMesher blockParticleMesher)
{
    public void MeshChunk(List<BlockVertex> vertices, Ent chunk, Vec3d origin)
    {
        foreach (var rigid in chunkRigids[chunk.Cloc])
        {
            if (!rigid.IsLoaded)
                continue;

            bool remotePlayer = rigid.IsRemote && rigid.IsPlayer;

            if (rigid.IsPlayer && rigid.CrackStage > 0)
                cracks.Mesh(vertices, rigid, origin);

            if (!remotePlayer && rigid.DroppedItem == default)
                continue;

            var worldPosition = rigid.IsRemote
                ? remoteInterpolation.Position(rigid)
                : Vec3d.Lerp(rigid.PrevPosition, rigid.Position, (float)tick.Alpha);

            if (remotePlayer)
            {
                playerBodyMesher.Mesh(
                    vertices,
                    worldPosition,
                    remoteInterpolation.LookAt(rigid),
                    (Vec3)origin);
            }
            else droppedItems.Mesh(vertices, rigid, worldPosition, origin);
        }
    }

    public void MeshBlockParticles(List<BlockVertex> vertices, Vec3d origin) =>
        blockParticleMesher.Mesh(vertices, origin);
}
