namespace Craftdig;

[Components]
public interface IModuleComponents
{
    // Common
    [ComponentToString] string ModuleName { get; set; }
    [ComponentToString] string Name { get; set; }
    int RuntimeIndex { get; set; }

    // Difficulty
    [ComponentToString] bool IsDifficulty { get; set; }
    float Order { get; set; }

    // Game mode
    [ComponentToString] bool IsGameMode { get; set; }
    bool GrantsCreativeAbilities { get; set; }
    Ent LockedDifficulty { get; set; }

    // Dimension
    [ComponentToString] bool IsDimension { get; set; }
    bool IsPlayerStart { get; set; }
    Ent NextDevDimension { get; set; }
    Vec3d Arrival { get; set; }
    Ent Air { get; set; }
    bool HasSkyLight { get; set; }
    Type TerrainGeneratorType { get; set; }
    Type? BiomeGeneratorType { get; set; }

    // Block
    [ComponentToString] bool IsBlock { get; set; }
    Ent IngredientGroup { get; set; }
    bool IsCraftingTable { get; set; }
    StationKind StationKind { get; set; }
    Ent BurningVariant { get; set; }
    Ent ColdVariant { get; set; }
    Ent SmeltsInto { get; set; }
    int FuelTicks { get; set; }
    bool IsBuildable { get; set; }
    bool IsSolid { get; set; }
    bool SupportsAttachments { get; set; }
    BlockAttachmentVariants? AttachmentVariants { get; set; }
    BlockAttachment? Attachment { get; set; }
    byte LightEmission { get; set; }
    byte LightOpacity { get; set; }
    int MaxStack { get; set; }
    int BreakTicks { get; set; }
    Ent BreakDrop { get; set; }
    int MinDropCount { get; set; }
    int MaxDropCount { get; set; }
    PickaxeTier RequiredPickaxe { get; set; }
    PickaxeTier PickaxeTier { get; set; }
    ToolKind ToolKind { get; set; }
    ToolKind EffectiveTool { get; set; }
    float MiningSpeed { get; set; }
    int Durability { get; set; }
    Ent TilledVariant { get; set; }
}
