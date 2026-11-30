namespace Craftdig;

public class WorldSocketState
{
    private DimensionScope? dimensionScope;
    private EntMutIdx worldPlayer;
    private byte[]? developmentName;
    private bool isWorldSyncReady;
    private InventoryActionState inventoryAction;

    public DimensionScope? DimensionScope
    {
        get => dimensionScope;
        set => dimensionScope = value;
    }

    public EntMutIdx WorldPlayer
    {
        get => worldPlayer;
        set => worldPlayer = value;
    }

    public byte[]? DevelopmentName
    {
        get => developmentName;
        set => developmentName = value;
    }

    public bool IsWorldSyncReady
    {
        get => isWorldSyncReady;
        set => isWorldSyncReady = value;
    }

    public uint LastInventoryActionSequence
    {
        get => inventoryAction.Sequence;
        set => inventoryAction.Sequence = value;
    }

    public InventoryActionStatus LastInventoryActionStatus
    {
        get => inventoryAction.Status;
        set => inventoryAction.Status = value;
    }

    public long LastInventoryActionRevision
    {
        get => inventoryAction.Revision;
        set => inventoryAction.Revision = value;
    }

    private struct InventoryActionState
    {
        public uint Sequence;
        public InventoryActionStatus Status;
        public long Revision;
    }
}
