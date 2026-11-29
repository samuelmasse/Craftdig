namespace Craftdig;

[Dimension]
public class DimensionConstruction(
    DimensionEnt dimension,
    DimensionBlocks blocks,
    DimensionPlayerBag playerBag,
    DimensionRigidBag rigidBag,
    DimensionSelected selected,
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
                blocks.TrySet(target.Loc, dimension.Air);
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
        if (ent.MiningLocation != loc || ent.MiningBlock != block)
            ResetMining(ent);
        if (block.BreakTicks <= 0)
            return;

        ent.MiningLocation = loc;
        ent.MiningBlock = block;
        int ticks = ++ent.MiningTicks;
        if (ticks < block.BreakTicks)
        {
            ent.CrackStage = 1 + (ticks - 1) * MiningStages.Count / block.BreakTicks;
            return;
        }

        if (blocks.TrySet(loc, dimension.Air))
            drops.Spawn(block.BreakDrop, loc);
        ResetMining(ent);
    }

    private void ResetMining(EntMutIdx ent)
    {
        if (ent.MiningTicks == 0)
            return;
        ent.MiningTicks = 0;
        ent.MiningBlock = default;
        ent.CrackStage = 0;
    }

    private void Place(EntMutIdx ent, Vec3i loc)
    {
        var slot = ent.HotBarSlots[ent.HotBarIndex];
        if (!slot.Item.IsBuildable || slot.Count <= 0 || !blocks.TryGet(loc, out var previous) || previous != dimension.Air)
            return;
        if (slot.Item.IsSolid && CollidesWithRigid(loc))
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
