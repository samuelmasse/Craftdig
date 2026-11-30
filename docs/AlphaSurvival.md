# Java Alpha survival checklist

The gameplay reference is Minecraft Java Alpha v1.2.6. Craftdig's wood species, Aether, and Creative mode remain part of the game. Each survival interaction should work in both a local world and on a dedicated server. [Mojang's archived release](https://piston-meta.mojang.com/v1/packages/1c888e4d8aed380db25aeb3835f5918297bb5e3a/a1.2.6.json)

## Starting point

- [x] Seeded terrain, trees, block placement, timed mining with cracks, loose items, and pickup.
- [x] Player inventories, personal and table crafting grids, wood recipes, and inventory shortcuts.
- [x] Multiplayer, saved worlds and player inventories, dimension travel infrastructure, sky light and block light.

## Implementation order

1. **Mining and resources**
   - [x] Generate coal, iron, gold, redstone, and diamond in stone. Veins can continue across chunk borders. Coal is available near the surface. Rarer deposits reward deeper mining. [Measured Alpha ore distribution](https://meeples10.github.io/resource-distribution/a1.2.6/graphs.html)
   - [x] Make wooden and stone picks craftable with any compatible planks and sticks. Stone yields cobblestone. The held pick determines mining speed and which drops can be harvested.
   - [x] Coal, redstone, and diamond drop resources. Iron and gold drop ore blocks for smelting.
2. **Chests**
   - [x] Craft and place a 27-slot chest. Two adjacent chests share a 54-slot view. Obstructions, placement rules, and breaking either half affect the correct half.
   - [x] Store each chest's slots at its dimension and block position. Two players can move items without duplication. Closing, disconnecting, unloading, and restarting preserve the contents. Breaking a chest spills its contents once.
3. **Furnaces**
   - [x] Craft a furnace from eight cobblestone. Reuse the world-owned container machinery for input, fuel, and output. Show remaining burn time, cooking progress, and the lit block.
   - [x] Smelt iron and gold ore into ingots and cobblestone into stone with coal or wood fuels. A full output pauses cooking.
   - [x] Tick each loaded furnace once regardless of viewers. Save its slots and timers. Both players see the same contents after reopening.
   - [ ] Add glass, bricks, and cooked food as their inputs arrive. Add facing on placement for chests and furnaces.
4. **Equipment and building**
   - [x] Craft pickaxes, axes, shovels, hoes, and swords in wood, stone, iron, gold, and diamond. Axes cut wood, shovels dig soil, and hoes till grass and dirt. Each tool keeps its own durability through inventory moves, drops, and saves.
   - [ ] Add armor, bows and arrows, and material storage blocks.
   - [x] Craft four torches from coal and a stick. Floor and wall torches emit level-14 block light and drop when their support breaks.
   - [ ] Add slabs, stairs, fences, doors, ladders, signs, paintings, glass, bricks, wool, paper, books, bookshelves, jukeboxes, and records. Verify recipes, placement, collision, light, and drops.
5. **Terrain and fluids**
   - [x] Generate branching Overworld caves across chunk borders, with surface entrances, exposed ore, and a bedrock floor.
   - [ ] Add springs, lakes, sand, gravel, clay, beaches, and obsidian. Implement fluid sources and flow, water and lava interactions, buckets, falling blocks, fire, and flint and steel.
   - [ ] Add Alpha biomes, climate, snow, ice, and plant distribution. Check surface and underground lighting over a day and night.
6. **Survival, mobs, and dungeons**
   - [ ] Add hearts, fall and contact damage, drowning, fire damage, knockback, armor, death drops, and respawn. Connect difficulty to spawning and damage.
   - [ ] Add pigs, sheep, cows, chickens, zombies, skeletons, spiders, creepers, and slimes. Implement spawning, movement, combat, and drops. Generate dungeons with spawners and loot chests.
7. **Farming and food**
   - [ ] Add saplings and tree growth, farmland hydration, seeds and wheat, reeds, cactus, flowers, mushrooms, pumpkins, and jack o'lanterns.
   - [ ] Add fishing, pork, bread, mushroom stew, and other Alpha foods. Eating restores hearts directly. Include eggs, milk, and the saddle interaction.
8. **Redstone**
   - [ ] Add dust connections and signal decay, redstone torches, levers, stone buttons, and pressure plates. Verify powered doors, TNT, neighboring block updates, and circuits spanning chunks.
9. **Transport**
   - [ ] Add boats, rails, track connections, rideable minecarts, chest minecarts, and furnace minecarts. Verify mounting, collisions, fuel, and shared movement.
10. **Nether and release inventory**
    - [ ] Build, light, and traverse obsidian portals in Survival. Link return portals with Nether distance scaling. Add netherrack, soul sand, glowstone drops, fire, lava, ghasts, and zombie pigmen. [Mojang's historical timeline](https://www.minecraft.net/en-us/15th-anniversary)
    - [ ] Compare remaining blocks, items, recipes, mob behaviors, sounds, and interactions with the archived release, including clocks and compasses. Verify a fresh-world run in singleplayer and on a dedicated server with two players.

For a fresh-world progression check, make a wooden pick, mine cobblestone, craft a stone pick, and harvest iron ore. Store the ore, smelt it, craft an iron pick, and mine a diamond. For a shared-world check, open the same double chest from two clients, move a stack concurrently, and restart the server while a furnace is cooking.
