namespace Craftdig;

public record class WoodFamily(string Name, Ent Dimension, int TreeWeight, EntMut Log, EntMut Leaves,
    EntMut Planks, EntMut Stick, EntMut CraftingTable);
