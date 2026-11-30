namespace Craftdig;

[Player]
public class PlayerChunks(
    DimensionChunks chunks,
    DimensionChunkReceiverHandlers chunkReceiverHandlers,
    DimensionLightChanges lightChanges,
    PlayerChunkUpdateQueue chunkUpdateQueue,
    PlayerChunkLightUpdateQueue lightUpdateQueue,
    PlayerEntSync entSync)
{
    private const int MaxChunkCompletionsPerFrame = 2;

    private QueueState state = new()
    {
        PendingBlocks = [],
        PendingLights = [],
        Watch = new(),
    };

    public bool IsReady(Vec2i cloc) =>
        chunks.TryGet(cloc, out var chunk) &&
        chunk.IsLoaded &&
        chunk.IsLightReady;

    public bool IsPending(Vec2i cloc) =>
        state.PendingBlocks.ContainsKey(cloc) || state.PendingLights.ContainsKey(cloc);

    public void Frame()
    {
        int blockCount = chunkUpdateQueue.Count;
        int lightCount = lightUpdateQueue.Count;
        int completed = 0;
        state.Watch.Restart();

        while ((blockCount > 0 || lightCount > 0) &&
               completed < MaxChunkCompletionsPerFrame &&
               state.Watch.Elapsed.TotalMilliseconds < 2)
        {
            bool progressed = false;

            if (blockCount > 0 && chunkUpdateQueue.TryDequeue(out var item))
            {
                var (cloc, blocks) = item;
                state.PendingBlocks[cloc] = blocks;

                if (TryComplete(cloc))
                    completed++;

                blockCount--;
                progressed = true;
            }

            if (completed < MaxChunkCompletionsPerFrame &&
                lightCount > 0 &&
                lightUpdateQueue.TryDequeue(out var update))
            {
                if (chunks.TryGet(update.Cloc, out var chunk) && chunk.IsLoaded)
                    Apply(chunk, update);
                else
                {
                    if (state.PendingLights.Remove(update.Cloc, out var previous))
                        previous.Light.Clear();

                    state.PendingLights.Add(update.Cloc, update);

                    if (TryComplete(update.Cloc))
                        completed++;
                }

                lightCount--;
                progressed = true;
            }

            if (!progressed)
                break;
        }
    }

    private bool TryComplete(Vec2i cloc)
    {
        if (!state.PendingBlocks.Remove(cloc, out var blocks) || !state.PendingLights.Remove(cloc, out var update))
        {
            if (blocks != null)
                state.PendingBlocks.Add(cloc, blocks);

            return false;
        }

        chunks.Alloc(cloc);
        var chunk = chunks[cloc];
        chunk.ChunkBlocks = blocks;
        chunk.ChunkLight = update.Light;
        chunk.IsLoaded = true;
        chunk.IsLightReady = true;
        chunkReceiverHandlers.Run(chunk);
        entSync.ChunkLoaded(cloc);
        return true;
    }

    private void Apply(EntMutIdx chunk, PlayerChunkLightUpdate update)
    {
        var current = chunk.ChunkLight;

        if (update.Full || current == null)
        {
            current?.Clear();
            chunk.ChunkLight = update.Light;
        }
        else
        {
            current.CopyFrom(update.Light, update.SectionMask);
            update.Light.Clear();
        }

        for (int sz = 0; sz < SectionHeight; sz++)
        {
            if ((update.SectionMask & (1u << sz)) != 0)
                lightChanges.AddSection(new(chunk.Cloc, sz));
        }
    }

    private struct QueueState
    {
        public Dictionary<Vec2i, ChunkBlocks> PendingBlocks;
        public Dictionary<Vec2i, PlayerChunkLightUpdate> PendingLights;
        public Stopwatch Watch;
    }
}
