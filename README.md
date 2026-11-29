# Craftdig

Craftdig is a C# Minecraft clone

## Worlds and dimensions

One save contains every registered dimension. Singleplayer and dedicated servers tick the world clock once and simulate
loaded chunks in every dimension, including the area around each arrival point. Each player profile saves its own
dimension and position. Multiplayer clients render the dimension assigned to them by the server.

In the development client, press F6 to travel Overworld → Nether → Aether → Overworld. The development server enables
this action for multiplayer. F3 shows the current dimension.

Inventory slots now save module indices. Player records containing inventory arrays from the previous runtime-handle
format require conversion before loading.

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
