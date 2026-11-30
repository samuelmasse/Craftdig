namespace Craftdig;

[Module]
public record class ModuleNative(
    EntMut OverworldDimension,
    EntMut NetherDimension,
    EntMut AetherDimension,

    EntMut SurvivalGameMode,
    EntMut CreativeGameMode,
    EntMut HardcoreGameMode,

    EntMut NormalDifficulty,
    EntMut HardDifficulty,
    EntMut PeacefulDifficulty,
    EntMut EasyDifficulty,

    EntMut AirBlock,
    EntMut GrassBlock,
    EntMut DirtBlock,
    EntMut FarmlandBlock,
    EntMut StoneBlock,
    EntMut BedrockBlock,
    EntMut CobblestoneBlock,
    EntMut ChestBlock,
    EntMut FurnaceBlock,
    EntMut BurningFurnaceBlock,
    EntMut GlowstoneBlock,
    EntMut TorchItem,

    EntMut ScoriaBlock,
    EntMut BasaltBlock,
    EntMut EmberstoneBlock,
    EntMut CloudLimestoneBlock,
    EntMut CloudgrassBlock,
    EntMut PlankGroup,
    EntMut StickGroup) : EntMutList;
