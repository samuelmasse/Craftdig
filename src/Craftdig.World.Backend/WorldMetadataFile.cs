namespace Craftdig;

public record WorldMetadataFile
{
    public string? Name { get; init; }
    public int? Seed { get; init; }
    public string? GameMode { get; init; }
    public string? Difficulty { get; init; }
}
