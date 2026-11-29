namespace Craftdig;

[Dimension]
public class DimensionConstruction(
    DimensionEnt dimension,
    DimensionBlocks blocks,
    DimensionPlayerBag playerBag,
    DimensionRigidBag rigidBag,
    DimensionSelected selected,
    DimensionStations stations,
    DimensionItemDrops drops)
{
    public void Tick()
    {
        foreach (var ent in playerBag.Ents)
            Tick(ent);
    }

    private void Tick(EntMutIdx ent)
    {
        var constr = ent.Construction;
        ent.Construction = default;

        if (ent.AwaitingConstructionInput)
        {
            if (ent.MiningTicks > 0 && (selected[ent]?.Loc != ent.MiningLocation ||
                !blocks.TryGet(ent.MiningLocation, out var existing) || existing != ent.MiningBlock))
                ResetMining(ent);
            return;
        }

        if (constr.Action == ConstructionAction.Remove && selected[ent] is { } target &&
            blocks.TryGet(target.Loc, out var block) && block.IsSolid)
        {
            if (ent.IsCreativePlayer)
            {
                if (blocks.TrySet(target.Loc, dimension.Air))
                    stations.Break(target.Loc, block);
            }
            else
                Mine(ent, target.Loc, block);
            return;
        }

        ResetMining(ent);
        if (constr.Action == ConstructionAction.Place && selected[ent] is { } face)
            Place(ent, face.Loc + face.Normal);
    }

    private void Mine(EntMutIdx ent, Vec3i loc, Ent block)
    {
        var tool = ent.HotBarSlots[ent.HotBarIndex].Item;

        if (ent.MiningLocation != loc || ent.MiningBlock != block || ent.MiningTool != tool)
            ResetMining(ent);
        if (block.BreakTicks <= 0)
            return;

        ent.MiningLocation = loc;
        ent.MiningBlock = block;
        ent.MiningTool = tool;
        bool harvest = block.RequiredPickaxe == PickaxeTier.None || tool != default && tool.PickaxeTier >= block.RequiredPickaxe;
        int duration = block.BreakTicks;

        if (!harvest)
            duration = (duration * 10 + 2) / 3;
        else if (block.RequiredPickaxe != PickaxeTier.None)
            duration = (duration + tool.PickaxeSpeed - 1) / tool.PickaxeSpeed;

        int ticks = ++ent.MiningTicks;

        if (ticks < duration)
        {
            ent.CrackStage = 1 + (ticks - 1) * MiningStages.Count / duration;
            return;
        }

        if (blocks.TrySet(loc, dimension.Air))
        {
            stations.Break(loc, block);

            if (harvest && block.BreakDrop != default)
            {
                int count = Random.Shared.Next(block.MinDropCount, block.MaxDropCount + 1);
                drops.Spawn(block.BreakDrop, loc, count);
            }
        }
        ResetMining(ent);
    }

    private void ResetMining(EntMutIdx ent)
    {
        if (ent.MiningTicks == 0)
            return;
        ent.MiningTicks = 0;
        ent.MiningBlock = default;
        ent.MiningTool = default;
        ent.CrackStage = 0;
    }

    private void Place(EntMutIdx ent, Vec3i loc)
    {
        var slot = ent.HotBarSlots[ent.HotBarIndex];
        if (!slot.Item.IsBuildable || slot.Count <= 0 || !blocks.TryGet(loc, out var previous) || previous != dimension.Air)
            return;
        if (slot.Item.IsSolid && CollidesWithRigid(loc))
            return;
        if (slot.Item.StationKind == StationKind.Chest && !stations.CanPlaceChest(loc))
            return;
        if (blocks.TrySet(loc, slot.Item) && !ent.IsCreativePlayer)
        {
            ent.HotBarSlots[ent.HotBarIndex] = slot.Count == 1 ? default : new(slot.Item, slot.Count - 1);
            ent.InventoryRevision++;
        }
    }

    private bool CollidesWithRigid(Vec3i loc)
    {
        var blockBox = new Box3d(loc, loc + Vec3i.One);

        foreach (var rigid in rigidBag.Ents)
        {
            if (rigid.DroppedItem == default && blockBox.IntersectsExclusive(rigid.HitBox.Translated(rigid.Position)))
                return true;
        }

        return false;
    }
}
