namespace Craftdig;

[Player]
public class PlayerDroppedItemMesher(
    WorldClock clock,
    WorldTick tick,
    DimensionPlayerBag players,
    DimensionRemoteInterpolation remote,
    DimensionLights lights,
    PlayerItemSpriteMesher sprites,
    PlayerBlockCubeMesher cubes)
{
    public void Mesh(List<BlockVertex> vertices, Ent drop, Vec3d position, Vec3d origin)
    {
        double time = clock.Time + tick.Alpha;
        float yaw = (float)(time * 0.09 % Math.Tau);
        position.Z += 0.14 + 0.065 * Math.Sin(time * 0.12);
        float size = (float)drop.HitBox.Size.X;
        var pickup = drop.Pickup;

        if (pickup != default)
        {
            foreach (var player in players.Ents)
            {
                if (player.Id != pickup.PlayerId)
                    continue;

                var target = player.IsRemote
                    ? remote.Position(player)
                    : Vec3d.Lerp(player.PrevPosition, player.Position, (float)tick.Alpha);
                target.Z -= player.IsCrouching ? 0.65 : 0.3;
                float progress = (float)Math.Clamp((time - pickup.StartTick) / ItemPickup.Duration, 0, 1);
                position = Vec3d.Lerp(position, target, progress);
                size *= 1 - 0.65f * progress;
                break;
            }
        }

        var item = drop.DroppedItem;

        if (item.IsBlock)
        {
            cubes.Mesh(vertices, position, origin, item.Faces, size, yaw);
            return;
        }

        var levels = lights.Get(position.ToLoc());
        var light = new Vec2(levels.Sky, levels.Block) / LightLevel.Max;
        var rotation = Quat.CreateFromAxisAngle(Vec3.UnitY, yaw);
        sprites.Mesh(vertices, item, (Vec3)(position.Swizzle() - origin), rotation, size, light);
    }
}
