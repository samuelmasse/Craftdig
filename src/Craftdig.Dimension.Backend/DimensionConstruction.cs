namespace Craftdig;

[Dimension]
public class DimensionConstruction(
    DimensionEnt dimension,
    DimensionBlocks blocks,
    DimensionPlayerBag playerBag,
    DimensionRigidBag rigidBag,
    DimensionSelected selected,
    DimensionStations stations,
    DimensionAttachments attachments,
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
            bool targetChanged = selected[ent]?.Loc != ent.MiningLocation;
            bool blockChanged = !blocks.TryGet(ent.MiningLocation, out var existing) || existing != ent.MiningBlock;

            if (ent.MiningTicks > 0 && (targetChanged || blockChanged))
                ResetMining(ent);

            return;
        }

        if (constr.Action == ConstructionAction.Remove && TryGetBreakable(ent, out var target, out var block))
        {
            if (ent.IsCreativePlayer)
            {
                attachments.ClearAttached(target.Loc);

                if (blocks.TrySet(target.Loc, dimension.Air))
                    stations.Break(target.Loc, block);
            }
            else Mine(ent, target.Loc, block);

            return;
        }

        ResetMining(ent);

        if (constr.Action == ConstructionAction.Use && selected[ent] is { } face)
        {
            var hand = Slots.Read(ent.HotBarSlots, ent.HotBarIndex).Item;

            if (hand != default && hand.ToolKind == ToolKind.Hoe)
                Till(ent, face.Loc);
            else Place(ent, face);
        }
    }

    private bool TryGetBreakable(EntMutIdx ent, out BlockSelection target, out Ent block)
    {
        block = default;

        if (selected[ent] is not { } hit || !blocks.TryGet(hit.Loc, out block))
        {
            target = default;
            return false;
        }

        target = hit;
        return block.IsSolid || block.Attachment != null;
    }

    private void Mine(EntMutIdx ent, Vec3i loc, Ent block)
    {
        var tool = Slots.Read(ent.HotBarSlots, ent.HotBarIndex).Item;

        if (ent.MiningLocation != loc || ent.MiningBlock != block || ent.MiningTool != tool)
            ResetMining(ent);

        if (block.BreakTicks <= 0)
            return;

        ent.MiningLocation = loc;
        ent.MiningBlock = block;
        ent.MiningTool = tool;
        bool harvest = block.RequiredPickaxe == PickaxeTier.None || tool != default && tool.PickaxeTier >= block.RequiredPickaxe;
        int duration = MiningDuration(block, tool, harvest);
        int ticks = ++ent.MiningTicks;

        if (ticks < duration)
        {
            ent.CrackStage = 1 + (ticks - 1) * MiningStages.Count / duration;
            return;
        }

        if (blocks.TrySet(loc, dimension.Air))
            FinishBreak(ent, loc, block, tool, harvest);

        ResetMining(ent);
    }

    private int MiningDuration(Ent block, Ent tool, bool harvest)
    {
        int duration = block.BreakTicks;

        if (!harvest)
            return (duration * 10 + 2) / 3;

        if (tool != default && tool.ToolKind != ToolKind.None && (tool.ToolKind == block.EffectiveTool || tool.ToolKind == ToolKind.Sword))
            return (int)MathF.Ceiling(duration / tool.MiningSpeed);

        return duration;
    }

    private void FinishBreak(EntMutIdx ent, Vec3i loc, Ent block, Ent tool, bool harvest)
    {
        stations.Break(loc, block);

        if (block.BreakTicks > 1 && tool != default && tool.Durability > 0 && tool.ToolKind is not (ToolKind.None or ToolKind.Hoe))
            WearTool(ent, tool.ToolKind == ToolKind.Sword ? 2 : 1);

        if (harvest && block.BreakDrop != default)
        {
            int count = Random.Shared.Next(block.MinDropCount, block.MaxDropCount + 1);
            drops.Spawn(new(block.BreakDrop, count), loc);
        }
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

    private void Till(EntMutIdx ent, Vec3i loc)
    {
        if (!blocks.TryGet(loc, out var block) || block.TilledVariant == default)
            return;

        if (loc.Z < HeightSize - 1 && (!blocks.TryGet(loc + (0, 0, 1), out var above) || above.IsSolid))
            return;

        if (blocks.TrySet(loc, block.TilledVariant) && !ent.IsCreativePlayer)
            WearTool(ent, 1);
    }

    private void WearTool(EntMutIdx ent, int amount)
    {
        int index = ent.HotBarIndex;
        var slot = Slots.Read(ent.HotBarSlots, index);

        if (slot.Item == default || slot.Item.Durability <= 0)
            return;

        int damage = slot.Damage + amount;
        Slots.WriteHotBar(ent, index, damage >= slot.Item.Durability ? default : slot with { Damage = damage });
        ent.InventoryRevision++;
    }

    private void Place(EntMutIdx ent, BlockSelection face)
    {
        var slot = Slots.Read(ent.HotBarSlots, ent.HotBarIndex);
        var loc = face.Loc + face.Normal;

        if (slot.Item == default || !slot.Item.IsBuildable || slot.Count <= 0)
            return;

        if (!blocks.TryGet(loc, out var previous) || previous != dimension.Air)
            return;

        var placed = slot.Item;

        if (slot.Item.AttachmentVariants is { } variants)
        {
            if (!variants.TryGet(face.Normal, out placed) || !blocks.TryGet(face.Loc, out var support) || !support.SupportsAttachments)
                return;
        }

        if (placed.IsSolid && CollidesWithRigid(loc))
            return;

        if (placed.StationKind == StationKind.Chest && !stations.CanPlaceChest(loc))
            return;

        if (blocks.TrySet(loc, placed) && !ent.IsCreativePlayer)
        {
            Slots.WriteHotBar(ent, ent.HotBarIndex, slot.WithCount(slot.Count - 1));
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
