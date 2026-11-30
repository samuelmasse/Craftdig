namespace Craftdig;

public class EntUpdateEncoder(EntSyncCatalog catalog, IEntSyncWriteResolver resolver, uint scopeId)
{
    private readonly byte[] buffer = new byte[
        ProtocolLimits.MaxMessageSize - Unsafe.SizeOf<EntUpdateCommand>()];

    public ulong SchemaHash => catalog.SchemaHash;

    public EntUpdateWriter CreateWriter() => new(buffer);

    public void Flush(NetSocket socket, ref EntUpdateWriter writer)
    {
        if (writer.Length == 0)
            return;

        socket.Send(writer.Command(scopeId), buffer.AsSpan(0, writer.Length));
        writer = new(buffer);
    }

    public void WriteCreate(NetSocket socket, ref EntUpdateWriter writer, Guid id, EntCreateFlags flags)
    {
        if (writer.TryWriteCreate(id, flags))
            return;

        Flush(socket, ref writer);

        if (!writer.TryWriteCreate(id, flags))
            throw new InvalidOperationException($"Ent create record for {id} exceeds maximum message size.");
    }

    public void WriteDelete(NetSocket socket, ref EntUpdateWriter writer, Guid id)
    {
        if (writer.TryWriteDelete(id))
            return;

        Flush(socket, ref writer);

        if (!writer.TryWriteDelete(id))
            throw new InvalidOperationException($"Ent delete record for {id} exceeds maximum message size.");
    }

    public void WriteFull(NetSocket socket, ref EntUpdateWriter writer, EntMutIdx ent, Guid id, bool owner)
    {
        TryMeasureFull(ent, owner, out ushort count, out int bytes);
        WriteFull(socket, ref writer, ent, id, owner, count, bytes);
    }

    public void WriteFull(
        NetSocket socket,
        ref EntUpdateWriter writer,
        EntMutIdx ent,
        Guid id,
        bool owner,
        ushort count,
        int bytes)
    {
        StartState(socket, ref writer, id, EntStateFlags.Full, count, bytes);

        foreach (var component in catalog.Components)
        {
            if (CanSend(component, owner) && component.Has(ent))
                writer.WritePresent(component, ent, resolver);
        }
    }

    public void WriteDiff(NetSocket socket, ref EntUpdateWriter writer, EntMutIdx ent, Guid id, bool owner)
    {
        if (!TryMeasureDiff(ent, owner, out ushort count, out int bytes))
            return;

        StartState(socket, ref writer, id, EntStateFlags.None, count, bytes);

        var changed = ent.ScratchedComponents!;

        for (int page = 0; page < changed.Length; page++)
        {
            ulong bits = changed[page];

            while (bits != 0)
            {
                int bit = BitOperations.TrailingZeroCount(bits);
                int ordinal = page * EntSyncCatalog.ComponentsPerMask + bit;
                bits &= bits - 1;

                if (ordinal >= catalog.Components.Length)
                    continue;

                var component = catalog[ordinal];

                if (!CanSend(component, owner))
                    continue;

                if (component.Has(ent))
                    writer.WritePresent(component, ent, resolver);
                else writer.WriteAbsent(component.Ordinal);
            }
        }
    }

    public bool TryMeasureFull(EntMutIdx ent, bool owner, out ushort count, out int bytes)
    {
        count = 0;
        bytes = 0;

        foreach (var component in catalog.Components)
        {
            if (!CanSend(component, owner) || !component.Has(ent))
                continue;

            count++;
            bytes += sizeof(ushort) + component.Measure(ent);
        }

        return count != 0;
    }

    public bool HasSyncedComponents(EntMutIdx ent, bool owner)
    {
        foreach (var component in catalog.Components)
        {
            if (CanSend(component, owner) && component.Has(ent))
                return true;
        }

        return false;
    }

    public bool HasAnySyncedComponents(EntMutIdx ent)
    {
        foreach (var component in catalog.Components)
        {
            if (component.Has(ent))
                return true;
        }

        return false;
    }

    public void ClearScratched(EntMutIdx ent)
    {
        ent.IsScratched = false;
        ent.ScratchedComponents?.AsSpan().Clear();
    }

    private void StartState(
        NetSocket socket,
        ref EntUpdateWriter writer,
        Guid id,
        EntStateFlags flags,
        ushort count,
        int bytes)
    {
        if (writer.TryStartState(id, flags, count, bytes))
            return;

        Flush(socket, ref writer);

        if (!writer.TryStartState(id, flags, count, bytes))
            throw new InvalidOperationException($"Ent {id} state ({bytes} bytes) exceeds maximum message size.");
    }

    private bool TryMeasureDiff(EntMutIdx ent, bool owner, out ushort count, out int bytes)
    {
        count = 0;
        bytes = 0;
        var changed = ent.ScratchedComponents;

        if (changed == null)
            return false;

        for (int page = 0; page < changed.Length; page++)
        {
            ulong bits = changed[page];

            while (bits != 0)
            {
                int bit = BitOperations.TrailingZeroCount(bits);
                int ordinal = page * EntSyncCatalog.ComponentsPerMask + bit;
                bits &= bits - 1;

                if (ordinal >= catalog.Components.Length)
                    continue;

                var component = catalog[ordinal];

                if (!CanSend(component, owner))
                    continue;

                count++;
                bytes += sizeof(ushort);

                if (component.Has(ent))
                    bytes += component.Measure(ent);
            }
        }

        return count != 0;
    }

    private static bool CanSend(EntSyncComponent component, bool owner) =>
        component.Audience == EntSyncAudience.Everyone ||
        component.Audience == (owner ? EntSyncAudience.Owner : EntSyncAudience.Observers);
}
