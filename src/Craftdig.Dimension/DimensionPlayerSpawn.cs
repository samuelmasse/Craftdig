namespace Craftdig;

[Dimension]
public class DimensionPlayerSpawn(DimensionEnt dimension)
{
    public void Initialize(EntMutIdx player)
    {
        player.HitBox = new Box3d((-0.3, -0.3, -1.62), (0.3, 0.3, 0.18));
        player.Position = dimension.Arrival;
        player.LookAt = (0, -1, 0);
        player.IsRigid = true;
        player.IsFlying = true;
        player.IsPlayer = true;
    }

    public void Prepare(EntMutIdx player)
    {
        player.CanFly = true;
        player.CanMove = true;
        player.CanSprint = true;
        player.CanJump = true;
        player.PrevPosition = player.Position;
        player.IsSeer = true;
    }
}
