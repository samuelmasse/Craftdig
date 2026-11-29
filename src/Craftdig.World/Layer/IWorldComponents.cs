namespace Craftdig;

[Components]
public interface IWorldComponents
{
    // Universe
    [Saved][Synced] bool IsUniverse { get; set; }
    [Saved][Synced] long Time { get; set; }

    // World location
    Ent WorldDimension { get; set; }
    bool IsWorldPlayer { get; set; }

    // Common
    [ComponentToString] Guid Id { get; set; }
    bool IsLoaded { get; set; }
}
