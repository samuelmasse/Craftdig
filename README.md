# Craftdig

Craftdig is a C# Minecraft clone

## Worlds and dimensions

Singleplayer simulates loaded chunks in every registered dimension, including each arrival area. The player's
saved dimension and position determine where they resume.

In the development client, press F6 to travel Overworld → Nether → Aether → Overworld. F3 shows the current dimension.

Inventory slots now save module indices. Player records containing inventory arrays from the previous runtime-handle
format require conversion before loading.

## Repository solution

From this checkout, generate the gitignored solution from projects and evaluated
dependencies, then open `Craftdig.slnx`:

```powershell
dotnet run --project ../AlvorKit/scripts/AlvorKit.Script.Solution -- --repo-root .
```

Add `--watch` for continuous updates. See
[the solution workflow](../AlvorKit/docs/Solutions.md) for discovery and CI.
