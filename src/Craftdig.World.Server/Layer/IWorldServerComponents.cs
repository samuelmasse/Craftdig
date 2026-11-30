namespace Craftdig;

[Components]
public interface IWorldServerComponents
{
    // Ent synchronization
    bool IsWorldSyncPublished { get; set; }
    bool IsScratched { get; set; }
    ulong[]? ScratchedComponents { get; set; }
}
