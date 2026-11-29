namespace Craftdig;

[Dimension]
public class DimensionFurnaces(DimensionStationIndex stations, DimensionBlocks blocks)
{
    public const int CookDuration = 200;

    public void Tick()
    {
        var furnaces = stations.Furnaces();

        while (furnaces.MoveNext())
        {
            var furnace = furnaces.Current;
            var loc = furnace.Position.ToLoc();

            if (blocks.TryGet(loc, out var block) && block.StationKind == StationKind.Furnace)
                Cook(furnace, loc, block);
        }
    }

    private void Cook(EntPtrIdx furnace, Vec3i loc, Ent block)
    {
        var slots = furnace.StoredSlots;
        var input = slots[Slots.FurnaceInput];
        var output = slots[Slots.FurnaceOutput];
        var result = input.Item == default ? default : input.Item.SmeltsInto;
        bool canCook = result != default && Slots.Space(output, result) > 0;
        int burn = furnace.BurnRemaining;

        if (burn == 0 && canCook)
        {
            var fuel = slots[Slots.FurnaceFuel];
            burn = fuel.Item == default ? 0 : fuel.Item.FuelTicks;

            if (burn > 0)
            {
                furnace.BurnDuration = burn;
                slots[Slots.FurnaceFuel] = Consume(fuel);
            }
        }

        if (burn > 0 && canCook)
        {
            if (++furnace.CookTicks == CookDuration)
            {
                slots[Slots.FurnaceInput] = Consume(input);
                slots[Slots.FurnaceOutput] = new(result, output.Count + 1);
                furnace.CookTicks = 0;
            }
        }
        else if (furnace.CookTicks != 0)
            furnace.CookTicks = 0;

        if (burn > 0)
            furnace.BurnRemaining = burn - 1;

        if (burn > 0 && block.BurningVariant != default)
            blocks.TrySet(loc, block.BurningVariant);
        else if (burn == 0 && block.ColdVariant != default)
            blocks.TrySet(loc, block.ColdVariant);
    }

    private static ItemSlot Consume(ItemSlot slot) => slot.Count == 1 ? default : new(slot.Item, slot.Count - 1);
}
