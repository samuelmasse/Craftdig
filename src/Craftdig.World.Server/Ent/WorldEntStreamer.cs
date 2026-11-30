namespace Craftdig;

[World]
public class WorldEntStreamer(
    WorldEntSyncCatalog catalog,
    DimensionEntSyncCatalog dimensionCatalog,
    WorldEnts ents,
    WorldEntSyncResolver resolver,
    WorldScratchedBag scratchedBag,
    WorldEntDisposals disposals,
    WorldPlayerSockets sockets)
{
    private readonly EntUpdateEncoder encoder = new(catalog, resolver, 0);
    private readonly List<EntMutIdx> scratched = [];
    private readonly List<Guid> disposed = [];

    public void Stream()
    {
        foreach (var ent in scratchedBag.Ents)
            scratched.Add(ent);

        while (disposals.TryTake(out var id))
            disposed.Add(id);

        var viewers = sockets.Span;

        foreach (var socket in viewers)
        {
            if (socket.WorldState.IsWorldSyncReady)
                WriteChanges(socket);
        }

        bool wroteBaseline = false;

        foreach (var socket in viewers)
        {
            if (!socket.WorldState.IsWorldSyncReady)
            {
                WriteBaseline(socket);
                wroteBaseline = true;
            }
        }

        if (viewers.Length != 0)
        {
            if (wroteBaseline)
                PublishBaselineEnts();
            else PublishScratchedEnts();
        }

        foreach (var ent in scratched)
            Finish(ent);

        scratched.Clear();
        disposed.Clear();
    }

    private void WriteChanges(NetSocket socket)
    {
        // End old lifetimes before publishing replacements that reuse the same ID.
        WriteDeletes(socket);
        WriteCreates(socket, false);
        WriteStates(socket, false);
    }

    private void WriteBaseline(NetSocket socket)
    {
        socket.Send(new EntSyncSchemaCommand(encoder.SchemaHash, dimensionCatalog.SchemaHash));
        WriteCreates(socket, true);
        WriteStates(socket, true);
        socket.WorldState.IsWorldSyncReady = true;
    }

    private void WriteCreates(NetSocket socket, bool baseline)
    {
        var writer = encoder.CreateWriter();

        if (baseline)
        {
            foreach (var ent in ents)
            {
                if (encoder.HasAnySyncedComponents(ent))
                    encoder.WriteCreate(socket, ref writer, ent.Id, CreateFlags(socket, ent));
            }
        }
        else
        {
            foreach (var ent in scratched)
            {
                if (!ent.IsWorldSyncPublished && encoder.HasAnySyncedComponents(ent))
                    encoder.WriteCreate(socket, ref writer, ent.Id, CreateFlags(socket, ent));
            }
        }

        encoder.Flush(socket, ref writer);
    }

    private void WriteStates(NetSocket socket, bool baseline)
    {
        var writer = encoder.CreateWriter();

        if (baseline)
        {
            foreach (var ent in ents)
            {
                if (encoder.HasAnySyncedComponents(ent))
                    encoder.WriteFull(socket, ref writer, ent, ent.Id, IsOwner(socket, ent));
            }
        }
        else
        {
            foreach (var ent in scratched)
            {
                if (!encoder.HasAnySyncedComponents(ent))
                    continue;

                if (ent.IsWorldSyncPublished)
                    encoder.WriteDiff(socket, ref writer, ent, ent.Id, IsOwner(socket, ent));
                else encoder.WriteFull(socket, ref writer, ent, ent.Id, IsOwner(socket, ent));
            }
        }

        encoder.Flush(socket, ref writer);
    }

    private void WriteDeletes(NetSocket socket)
    {
        var writer = encoder.CreateWriter();

        foreach (var ent in scratched)
        {
            if (ent.IsWorldSyncPublished && !encoder.HasAnySyncedComponents(ent))
                encoder.WriteDelete(socket, ref writer, ent.Id);
        }

        foreach (Guid id in disposed)
            encoder.WriteDelete(socket, ref writer, id);

        encoder.Flush(socket, ref writer);
    }

    private void PublishBaselineEnts()
    {
        foreach (var ent in ents)
        {
            if (!ent.IsWorldSyncPublished && encoder.HasAnySyncedComponents(ent))
                Publish(ent);
        }
    }

    private void PublishScratchedEnts()
    {
        foreach (var ent in scratched)
        {
            if (!ent.IsWorldSyncPublished && encoder.HasAnySyncedComponents(ent))
                Publish(ent);
        }
    }

    private static void Publish(EntMutIdx ent) => ent.IsWorldSyncPublished = true;

    private void Finish(EntMutIdx ent)
    {
        if (ent.IsWorldSyncPublished && !encoder.HasAnySyncedComponents(ent))
            ent.IsWorldSyncPublished = false;

        encoder.ClearScratched(ent);
    }

    private static EntCreateFlags CreateFlags(NetSocket socket, EntMutIdx ent) =>
        IsOwner(socket, ent) ? EntCreateFlags.Owner : EntCreateFlags.None;

    private static bool IsOwner(NetSocket socket, EntMutIdx ent) => (Ent)socket.WorldState.WorldPlayer == ent;
}
