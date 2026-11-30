namespace Craftdig;

public class DimensionSocketState
{
    private readonly HashSet<Vec2i> streamedChunks = [];
    private EntMutIdx player;
    private bool awaitingDimensionReady;
    private bool crouchHeld;
    private PlayerSpawnPhase spawnPhase;
    private Vec2i terrainLoadCenter;
    private byte terrainLoadSideLength;

    public HashSet<Vec2i> StreamedChunks => streamedChunks;

    public EntMutIdx Player
    {
        get => player;
        set => player = value;
    }

    public bool AwaitingDimensionReady
    {
        get => awaitingDimensionReady;
        set => awaitingDimensionReady = value;
    }

    public bool CrouchHeld
    {
        get => crouchHeld;
        set => crouchHeld = value;
    }

    public PlayerSpawnPhase SpawnPhase
    {
        get => spawnPhase;
        set => spawnPhase = value;
    }

    public Vec2i TerrainLoadCenter
    {
        get => terrainLoadCenter;
        set => terrainLoadCenter = value;
    }

    public byte TerrainLoadSideLength
    {
        get => terrainLoadSideLength;
        set => terrainLoadSideLength = value;
    }
}
