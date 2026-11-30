namespace Craftdig;

[Player]
public class PlayerEntUpdateValidator(
    WorldEntSyncCatalog worldCatalog,
    DimensionEntSyncCatalog dimensionCatalog,
    WorldModuleIndices moduleIndices,
    WorldEntReplicas worldReplicas,
    PlayerEntReplicas replicas) : IEntSyncReadValidator
{
    private PacketState packet = new()
    {
        Created = [],
        Owners = [],
        Deleted = []
    };

    public bool Validate(PlayerEntUpdate update)
    {
        ResetPacketState(update.Command.ScopeId);

        var command = update.Command;
        var catalog = Catalog(command.ScopeId);
        var validator = new EntUpdateValidator(update.Buffer.AsSpan(0, update.Length));

        if (!ValidateCreateRecords(command.ScopeId, command.CreateCount, ref validator))
            return false;

        if (!ValidateStateRecords(command.ScopeId, command.StateCount, catalog, ref validator))
            return false;

        if (!ValidateDeleteRecords(command.ScopeId, command.DeleteCount, ref validator))
            return false;

        // Counts describe the complete payload. Trailing bytes indicate a schema or framing error.
        return validator.Complete;
    }

    bool IEntSyncReadValidator.IsModuleIndexValid(int index) => moduleIndices.Contains(index);

    bool IEntSyncReadValidator.IsEntIdValid(Guid id) => IsKnown(packet.ScopeId, id);

    private void ResetPacketState(uint scopeId)
    {
        packet.ScopeId = scopeId;
        packet.Created.Clear();
        packet.Owners.Clear();
        packet.Deleted.Clear();
    }

    private bool ValidateCreateRecords(uint scopeId, ushort count, ref EntUpdateValidator validator)
    {
        for (int i = 0; i < count; i++)
        {
            if (!validator.TryReadCreate(out var record) ||
                record.Id == Guid.Empty ||
                (record.Flags & ~EntCreateFlags.Owner) != 0 ||
                ContainsReplica(scopeId, record.Id) ||
                !packet.Created.Add(record.Id))
                return false;

            if ((record.Flags & EntCreateFlags.Owner) != 0)
                packet.Owners.Add(record.Id);
        }

        return true;
    }

    private bool ValidateStateRecords(
        uint scopeId,
        ushort count,
        EntSyncCatalog catalog,
        ref EntUpdateValidator validator)
    {
        int pageCount = (catalog.Components.Length + EntSyncCatalog.ComponentsPerMask - 1) /
            EntSyncCatalog.ComponentsPerMask;
        Span<ulong> componentsSeen = stackalloc ulong[pageCount];

        for (int i = 0; i < count; i++)
        {
            if (!validator.TryReadState(out var record) ||
                record.Id == Guid.Empty ||
                (record.Flags & ~EntStateFlags.Full) != 0 ||
                !IsKnown(scopeId, record.Id))
                return false;

            bool isOwner = IsOwner(scopeId, record.Id);
            componentsSeen.Clear();

            if (!ValidateStateComponents(
                    record.ComponentCount,
                    catalog,
                    isOwner,
                    componentsSeen,
                    ref validator))
                return false;
        }

        return true;
    }

    private bool ValidateStateComponents(
        ushort count,
        EntSyncCatalog catalog,
        bool isOwner,
        scoped Span<ulong> componentsSeen,
        ref EntUpdateValidator validator)
    {
        for (int i = 0; i < count; i++)
        {
            if (!validator.TryReadComponent(out var token) || token.Ordinal >= catalog.Components.Length)
                return false;

            int page = token.Ordinal / EntSyncCatalog.ComponentsPerMask;
            ulong bit = 1UL << (token.Ordinal % EntSyncCatalog.ComponentsPerMask);

            if ((componentsSeen[page] & bit) != 0)
                return false;

            componentsSeen[page] |= bit;

            var component = catalog[token.Ordinal];

            if (!CanReceive(component, isOwner) ||
                token.IsPresent && !validator.TryReadPresent(component, this))
                return false;
        }

        return true;
    }

    private bool ValidateDeleteRecords(uint scopeId, ushort count, ref EntUpdateValidator validator)
    {
        for (int i = 0; i < count; i++)
        {
            if (!validator.TryReadDelete(out var record) ||
                record.Id == Guid.Empty ||
                !IsKnown(scopeId, record.Id) ||
                !packet.Deleted.Add(record.Id))
                return false;
        }

        return true;
    }

    private bool ContainsReplica(uint scopeId, Guid id) =>
        scopeId == 0 ? worldReplicas.Contains(id) : replicas.Contains(id);

    private bool IsKnown(uint scopeId, Guid id) => ContainsReplica(scopeId, id) || packet.Created.Contains(id);

    private bool IsOwner(uint scopeId, Guid id) => packet.Created.Contains(id)
        ? packet.Owners.Contains(id)
        : scopeId == 0 ? worldReplicas.IsOwner(id) : replicas.IsOwner(id);

    private EntSyncCatalog Catalog(uint scopeId) => scopeId == 0 ? worldCatalog : dimensionCatalog;

    private static bool CanReceive(EntSyncComponent component, bool isOwner) =>
        component.Audience == EntSyncAudience.Everyone ||
        component.Audience == (isOwner ? EntSyncAudience.Owner : EntSyncAudience.Observers);

    private struct PacketState
    {
        public uint ScopeId;
        public HashSet<Guid> Created;
        public HashSet<Guid> Owners;
        public HashSet<Guid> Deleted;
    }
}
