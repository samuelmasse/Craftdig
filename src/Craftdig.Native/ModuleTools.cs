namespace Craftdig;

[Module]
public class ModuleTools(ModuleEntsMut ents, ModuleNative m, ModuleCraftingRecipes recipes)
{
    private readonly List<(string Palette, EntMut Item)> tools = [];

    public ReadOnlySpan<(string Palette, EntMut Item)> All => CollectionsMarshal.AsSpan(tools);

    public void Register(string material, string palette, Ent head, PickaxeTier tier, int speed, int durability, int hoeDurability)
    {
        var stick = m.StickGroup;
        var pick = Tool(ToolKind.Pickaxe, speed, durability);
        pick.PickaxeTier = tier;
        recipes.AddShaped((3, 3), [head, head, head, default, stick, default, default, stick, default], pick, 1);
        recipes.AddShaped((2, 3), [head, head, head, stick, default, stick], Tool(ToolKind.Axe, speed, durability), 1, allowMirror: true);
        recipes.AddShaped((1, 3), [head, stick, stick], Tool(ToolKind.Shovel, speed, durability), 1);
        recipes.AddShaped((2, 3), [head, head, default, stick, default, stick], Tool(ToolKind.Hoe, 1, hoeDurability), 1, allowMirror: true);
        recipes.AddShaped((1, 3), [head, head, stick], Tool(ToolKind.Sword, 1.5f, durability), 1);

        EntMut Tool(ToolKind kind, float miningSpeed, int uses)
        {
            var item = ents.GetOrAdd(material + kind + "Item");
            item.Mutate().Name(material + " " + kind).ToolKind(kind).MiningSpeed(miningSpeed).Durability(uses).MaxStack(1);
            tools.Add((palette, item));
            return item;
        }
    }
}
