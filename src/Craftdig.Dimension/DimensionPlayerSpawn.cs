namespace Craftdig;

[Dimension]
public class DimensionPlayerSpawn(WorldMeta world, DimensionEnt dimension)
{
    public void Initialize(EntMutIdx player)
    {
        player.HitBox = new Box3d((-0.3, -0.3, -1.62), (0.3, 0.3, 0.18));
        player.Position = dimension.Arrival;
        player.LookAt = (0, -1, 0);
        player.IsRigid = true;
        player.IsFlying = world.GameMode.GrantsCreativeAbilities;
        player.IsPlayer = true;
    }

    public void Prepare(EntMutIdx player)
    {
        player.IsCreativePlayer = world.GameMode.GrantsCreativeAbilities;
        if (!player.IsCreativePlayer)
            player.IsFlying = false;
        player.MiningTicks = 0;
        player.CrackStage = 0;
        player.CanMove = true;
        player.CanSprint = true;
        player.CanJump = true;
        player.PrevPosition = player.Position;
        player.IsSeer = true;
    }
}
