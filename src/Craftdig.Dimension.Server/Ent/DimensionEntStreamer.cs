namespace Craftdig;

[Dimension]
public class DimensionEntStreamer(
    DimensionEntSyncCatalog catalog,
    WorldEntSyncResolver resolver,
    DimensionSyncScope syncScope,
    DimensionScratchedBag scratchedBag,
    DimensionEntDisposals disposals,
    DimensionSyncChunks syncChunks,
    DimensionSockets sockets)
{
    private readonly EntUpdateEncoder encoder = new(catalog, resolver, syncScope.Id);
    private readonly List<EntMutIdx> scratched = [];
    private readonly List<DimensionEntDisposal> disposed = [];
    private readonly List<(EntMutIdx Ent, ushort Count, int Bytes)> entering = [];

    public void Stream()
    {
        foreach (var ent in scratchedBag.Ents)
            scratched.Add(ent);

        while (disposals.TryTake(out var entry))
            disposed.Add(entry);

        foreach (var socket in sockets.Span)
        {
            if (socket.WorldState.IsWorldSyncReady)
                Stream(socket);
        }

        foreach (var ent in scratched)
            Finish(ent);

        scratched.Clear();
        disposed.Clear();
    }

    public void EnterChunk(NetSocket socket, Vec2i cloc)
    {
        if (!syncChunks.TryGet(cloc, out var ents))
            return;

        entering.Clear();

        foreach (var ent in ents)
        {
            if (!IsOwner(socket, ent) && encoder.TryMeasureFull(ent, false, out ushort count, out int bytes))
                entering.Add((ent, count, bytes));
        }

        if (entering.Count == 0)
            return;

        var writer = encoder.CreateWriter();

        foreach (var (ent, _, _) in entering)
            encoder.WriteCreate(socket, ref writer, ent.Id, EntCreateFlags.None);

        encoder.Flush(socket, ref writer);

        writer = encoder.CreateWriter();

        foreach (var (ent, count, bytes) in entering)
            encoder.WriteFull(socket, ref writer, ent, ent.Id, false, count, bytes);

        encoder.Flush(socket, ref writer);
        entering.Clear();
    }

    public void LeaveChunk(NetSocket socket, Vec2i cloc)
    {
        if (!syncChunks.TryGet(cloc, out var ents))
            return;

        var writer = encoder.CreateWriter();

        foreach (var ent in ents)
        {
            if (!IsOwner(socket, ent))
                encoder.WriteDelete(socket, ref writer, ent.Id);
        }

        encoder.Flush(socket, ref writer);
    }

    private void Stream(NetSocket socket)
    {
        // End old lifetimes before publishing replacements that reuse the same ID.
        WriteDeletes(socket);
        WriteCreates(socket);
        WriteStates(socket);
    }

    private void WriteCreates(NetSocket socket)
    {
        var writer = encoder.CreateWriter();

        foreach (var ent in scratched)
        {
            bool owner = IsOwner(socket, ent);

            if (WasVisible(socket, ent) || !IsVisible(socket, ent))
                continue;

            var flags = owner ? EntCreateFlags.Owner : EntCreateFlags.None;
            encoder.WriteCreate(socket, ref writer, ent.Id, flags);
        }

        encoder.Flush(socket, ref writer);
    }

    private void WriteStates(NetSocket socket)
    {
        var writer = encoder.CreateWriter();

        foreach (var ent in scratched)
        {
            bool owner = IsOwner(socket, ent);
            bool wasVisible = WasVisible(socket, ent);
            bool isVisible = IsVisible(socket, ent);

            if (!isVisible)
                continue;

            if (!wasVisible)
                encoder.WriteFull(socket, ref writer, ent, ent.Id, owner);
            else encoder.WriteDiff(socket, ref writer, ent, ent.Id, owner);
        }

        encoder.Flush(socket, ref writer);
    }

    private void WriteDeletes(NetSocket socket)
    {
        var writer = encoder.CreateWriter();

        foreach (var ent in scratched)
        {
            if (WasVisible(socket, ent) && !IsVisible(socket, ent))
                encoder.WriteDelete(socket, ref writer, ent.Id);
        }

        var streamed = socket.DimensionState.StreamedChunks;

        foreach (var entry in disposed)
        {
            if (entry.Owner == socket ||
                entry.Cloc != null && streamed.Contains(entry.Cloc.Value))
                encoder.WriteDelete(socket, ref writer, entry.Id);
        }

        encoder.Flush(socket, ref writer);
    }

    private bool WasVisible(NetSocket socket, EntMutIdx ent)
    {
        if (IsOwner(socket, ent))
            return ent.IsOwnerSyncPublished;

        var cloc = ent.SyncCloc;
        return cloc != null && socket.DimensionState.StreamedChunks.Contains(cloc.Value);
    }

    private bool IsVisible(NetSocket socket, EntMutIdx ent)
    {
        bool owner = IsOwner(socket, ent);

        if (!ent.IsLoaded ||
            !ent.Has<Vec3d, DimensionComponents.Position>() ||
            !encoder.HasSyncedComponents(ent, owner))
            return false;

        if (owner)
            return true;

        return socket.DimensionState.StreamedChunks.Contains(Cloc(ent));
    }

    private void Finish(EntMutIdx ent)
    {
        var previous = ent.SyncCloc;
        bool hasPosition = ent.IsLoaded && ent.Has<Vec3d, DimensionComponents.Position>();

        if (hasPosition && encoder.HasSyncedComponents(ent, false))
        {
            var current = Cloc(ent);
            syncChunks.Move(ent, previous, current);
            ent.SyncCloc = current;
        }
        else
        {
            syncChunks.Remove(ent, previous);
            ent.SyncCloc = null;
        }

        ent.IsOwnerSyncPublished = hasPosition && encoder.HasSyncedComponents(ent, true);
        encoder.ClearScratched(ent);
    }

    private static bool IsOwner(NetSocket socket, EntMutIdx ent) => (Ent)socket.DimensionState.Player == ent;
    private static Vec2i Cloc(EntMutIdx ent) => ent.Position.ToLoc().Xy.ToCloc();
}
