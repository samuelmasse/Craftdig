namespace Craftdig;

[Dimension]
public class DimensionItemDrops(
    WorldClock clock,
    DimensionEntArena arena,
    DimensionPlayerBag players,
    DimensionPlayerIndex playerIndex,
    DimensionChunkRigids chunks)
{
    private const float Size = 0.3f;
    private const double PickupRadius = 2.5;

    private readonly Dictionary<EntMutIdx, EntPtrIdx> allocations = [];
    private readonly Dictionary<EntMutIdx, (Guid PlayerId, double DistanceSquared)> nearest = [];
    private readonly List<EntPtrIdx> flying = [];

    public void Spawn(ItemSlot stack, Vec3i loc)
    {
        Spawn(stack, (Vec3d)loc + new Vec3d(0.5), (0, 0, 0.1));
    }

    public void Toss(EntMutIdx player, ItemSlot stack)
    {
        var forward = player.LookAt == default ? Vec3d.Zero : player.LookAt.Normalized;
        var velocity = player.Velocity + forward * 0.38 + new Vec3d(0, 0, 0.14);
        var drop = Spawn(stack, player.Position - new Vec3d(0, 0, 0.15), velocity);
        drop.ThrownBy = player.Id;
        drop.ThrowerPickupAfter = clock.Time + 40;
    }

    private EntPtrIdx Spawn(ItemSlot stack, Vec3d position, Vec3d velocity)
    {
        var drop = arena.Alloc();
        drop.Mutate()
            .DroppedItem(stack.Item)
            .ExtraDropCount(stack.Count - 1)
            .DropDamage(stack.Damage)
            .Position(position)
            .PrevPosition(position)
            .Velocity(velocity)
            .HitBox(new Box3d(new Vec3d(-Size / 2), new Vec3d(Size / 2)))
            .IsProjectile(true)
            .IsRigid(true)
            .PickupAfter(clock.Time + 4)
            .IsLoaded(true);
        Track(drop);
        return drop;
    }

    public void Track(EntPtrIdx drop) => allocations.Add(drop, drop);

    public void Untrack(EntMutIdx drop) => allocations.Remove(drop);

    public void Collect()
    {
        FinishPickups();

        foreach (var player in players.Ents)
        {
            var body = player.HitBox.Translated(player.Position);
            var min = (body.Min - new Vec3d(PickupRadius)).ToLoc().Xy.ToCloc();
            var max = (body.Max + new Vec3d(PickupRadius)).ToLoc().Xy.ToCloc();

            for (int y = min.Y; y <= max.Y; y++)
            {
                for (int x = min.X; x <= max.X; x++)
                    FindCollectors(player, body, new(x, y));
            }
        }

        foreach (var (drop, collector) in nearest)
        {
            drop.Mutate().Pickup(new(collector.PlayerId, clock.Time));
            flying.Add(allocations[drop]);
        }

        nearest.Clear();
    }

    private void FindCollectors(EntMutIdx player, Box3d body, Vec2i cloc)
    {
        foreach (var drop in chunks[cloc])
        {
            if (drop.DroppedItem == default || !drop.IsLoaded || drop.Pickup != default || clock.Time < drop.PickupAfter)
                continue;
            if (drop.ThrownBy == player.Id && clock.Time < drop.ThrowerPickupAfter)
                continue;
            double distance = body.DistanceSquaredTo(drop.Position);

            if (distance > PickupRadius * PickupRadius || nearest.TryGetValue(drop, out var closer) && closer.DistanceSquared <= distance)
                continue;

            if (!Slots.HasRoom(player, new(drop.DroppedItem, 1, drop.DropDamage)))
                continue;

            nearest[drop] = (player.Id, distance);
        }
    }

    private void FinishPickups()
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var drop = flying[i];
            var pickup = drop.Pickup;
            bool active = playerIndex.TryGet(pickup.PlayerId, out var player) && player.IsLoaded && drop.IsLoaded;

            if (active && clock.Time - pickup.StartTick < ItemPickup.Duration)
                continue;

            flying.RemoveAt(i);

            if (!active)
            {
                drop.Pickup = default;
                continue;
            }

            int count = 1 + drop.ExtraDropCount;
            int left = Slots.Store(player, new(drop.DroppedItem, count, drop.DropDamage));

            if (left < count)
                player.InventoryRevision++;

            if (left == 0)
            {
                allocations.Remove(drop);
                drop.Dispose();
            }
            else
            {
                drop.ExtraDropCount = left - 1;
                drop.Pickup = default;
            }
        }
    }
}
