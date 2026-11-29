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

    EntMut GrassFace,
    EntMut GrassSideFace,
    EntMut StoneFace,
    EntMut DirtFace,
    EntMut GlowstoneFace,

    EntMut AirBlock,
    EntMut GrassBlock,
    EntMut DirtBlock,
    EntMut StoneBlock,
    EntMut GlowstoneBlock,

    EntMut ScoriaFace,
    EntMut BasaltFace,
    EntMut EmberstoneFace,
    EntMut CloudLimestoneFace,
    EntMut CloudgrassFace,
    EntMut CloudgrassSideFace,
    EntMut SilverwoodFace,
    EntMut SilverwoodEndFace,
    EntMut SunLeavesFace,

    EntMut ScoriaBlock,
    EntMut BasaltBlock,
    EntMut EmberstoneBlock,
    EntMut CloudLimestoneBlock,
    EntMut CloudgrassBlock,
    EntMut SilverwoodBlock,
    EntMut SunLeavesBlock,

    EntMut OakLogBlock,
    EntMut OakLogFace,
    EntMut OakEndFace,
    EntMut OakLeavesBlock,
    EntMut OakLeavesFace,
    EntMut BirchLogBlock,
    EntMut BirchLogFace,
    EntMut BirchEndFace,
    EntMut BirchLeavesBlock,
    EntMut BirchLeavesFace) : EntMutList;
