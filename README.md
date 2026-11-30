# Craftdig

Craftdig is a C# Minecraft clone

## Worlds and dimensions

One save contains every registered dimension. Singleplayer and dedicated servers tick the world clock once and simulate
loaded chunks in every dimension, including the area around each arrival point. Each player profile saves its own
dimension and position. Multiplayer clients render the dimension assigned to them by the server.

In Survival, hold the primary mouse button on a block to mine it. Cracks show progress. Loose items spin and bob,
then fly into your inventory when you are close enough and have room. Grass drops dirt. Press Q to toss one item
from the selected hotbar slot, or hover over a carried item in the inventory and press Q. Other players can pick
up your toss before you can reclaim it. In Creative, blocks break instantly and players can fly.

Oak and birch trees grow in newly generated Overworld terrain. Silverwood grows in the Aether.
Press E to open the personal 2×2 crafting grid. One log makes four matching planks. Two planks in a
vertical line make four sticks. Four planks in a square make one crafting table. Each wood has its
own planks, sticks, and table. If you mix planks, the upper-left plank in the recipe determines the wood.

Place a table and right-click it to use its 3×3 grid. Recipes work anywhere they fit. Click the
result to craft one batch. Each player has private crafting slots, even when using the same table.
Closing the grid returns ingredients and the item on the cursor to your inventory. Overflow drops nearby.

### Mining, storage, and smelting

At a crafting table, place three planks across the top and two sticks down the middle to make a wooden pickaxe.
Mine stone for cobblestone, then use three cobblestone in the same pattern for a stone pickaxe. Newly generated
Overworld chunks contain coal, iron, gold, redstone, and diamond veins. A wooden pick can harvest coal, a stone
pick can harvest iron, and an iron pick can harvest all five. Breaking an ore with an insufficient pick loses the drop.

In new Overworld chunks, branching caves expose ore veins and sometimes open onto the surface. A continuous bedrock
floor with an uneven upper edge marks the bottom of the world. Bedrock is unbreakable in Survival.

Place one coal above any wood stick in either crafting grid to make four torches. Place a torch on a solid floor or wall
to light the area. Breaking its support drops the torch.

Eight planks around an empty center make a chest. Right-click to open its 27 slots. Place a second chest beside
it for 54 slots, and keep the lids clear. Players share the same contents. Breaking one half drops only its contents.

Eight cobblestone around an empty center make a furnace. Add iron ore, gold ore, or cobblestone to the input
and coal or wood to the fuel slot. One item takes ten seconds. A piece of coal smelts eight items. Furnaces
keep working while their chunks are loaded and resume from saved progress after a restart.

The [Alpha survival checklist](docs/AlphaSurvival.md) tracks the remaining gameplay features.

### Inventory controls

| Input                                          | Action                                                                               |
| ---------------------------------------------- | ------------------------------------------------------------------------------------ |
| Left-click / right-click a stack               | Pick up the whole stack / half, rounded up.                                          |
| Hold right and drag a carried stack            | Place one item in each compatible slot you cross.                                    |
| Hold left and drag a carried stack             | Divide items evenly across the selected slots. The remainder stays on the cursor.    |
| Shift-click a stack                            | Move it between the hotbar and inventory, or return crafting ingredients to storage. |
| Shift-click a crafting result                  | Craft as many complete batches as the ingredients and inventory space allow.         |
| Double-click a stack                           | Gather matching items into the cursor stack up to its limit.                         |
| Hover and press 1–9                            | Swap with that hotbar slot, or craft one batch from the result into it if it fits.   |
| Q / Ctrl+Q                                     | Drop one item / the whole stack from the hovered slot or selected hotbar slot.       |
| Left-click / right-click outside the inventory | Drop the whole cursor stack / one item.                                              |

In a Creative world in the development client, press F6 to travel Overworld → Nether → Aether → Overworld.
The development server also supports this action in Creative. F3 shows the current dimension.

New worlds store each player's dimension, position, and inventory together in `Players/<guid>.player`.
Travel commits this record before the game switches dimensions. Ordinary movement and inventory changes save
in the background. A damaged player record is restored from its previous valid copy in `.bak` when available.

The world seed and ID tables have checksummed backup copies. Terrain workers publish each changed region index
after flushing the new section data. When loading a damaged section, the game logs its coordinates and regenerates
it from the seed. Edits in that section can be lost. Healthy sections in the same chunk keep their edits.

This development save format requires a new world. Earlier saves lack the protected ID tables and player records.

## Adding a wood family

Add a `Wood(...)` entry in `ModuleNativeLoader` with the species name, dimension, and relative tree weight.
The entry registers its logs, leaves, planks, sticks, crafting tables, and recipes on both client and server.
Put `Log.png`, `End.png`, `Leaves.png`, and a single-row `Palette.png` in `Textures/Wood/<species>/` in the native
frontend resources. The four shared grayscale templates map black to the leftmost swatch and white to the rightmost,
preserving each pixel’s alpha.

## Scope lifetimes

The game scope chain is App → Module → World → Dimension. A local player view belongs to its dimension.
The dedicated server runtime belongs to the world alongside its dimensions.

Scope framework projects keep their loaders, unloaders, component declarations, and resource owners in
`Layer/`. Scope types and attributes live in `Layer/Scope/`. Each participating layer has a loader and
an unloader. The host composes them in load order and unloads them in reverse. Each game scope logs once
after releasing its resources. Menus coordinate transitions and native mods supply content.

## Repository solution

From this checkout, generate the gitignored solution from projects and evaluated
dependencies, then open `Craftdig.slnx`:

```powershell
dotnet run --project ../AlvorKit/scripts/AlvorKit.Script.Solution -- --repo-root .
```

Add `--watch` for continuous updates. See
[the solution workflow](../AlvorKit/docs/Solutions.md) for discovery and CI.
