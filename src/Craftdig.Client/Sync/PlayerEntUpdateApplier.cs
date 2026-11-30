namespace Craftdig;

[Player]
public class PlayerEntUpdateApplier(
    WorldEntSyncCatalog worldCatalog,
    DimensionEntSyncCatalog dimensionCatalog,
    WorldModuleIndices moduleIndices,
    WorldUniverse universe,
    WorldEntReplicas worldReplicas,
    DimensionRemoteInterpolation remoteInterpolation,
    PlayerEntReplicas replicas,
    PlayerInventoryActions inventory) : IEntSyncReadResolver
{
    public void Apply(PlayerEntUpdate update)
    {
        var command = update.Command;
        var catalog = Catalog(command.ScopeId);
        var reader = new EntUpdateReader(command, update.Buffer.AsSpan(0, update.Length));

        ApplyCreateRecords(command.ScopeId, ref reader);
        ApplyStateRecords(command.ScopeId, catalog, ref reader);
        ApplyDeleteRecords(command.ScopeId, ref reader);
    }

    Ent IEntSyncReadResolver.ModuleEnt(int index) => moduleIndices[index];

    EntMutIdx IEntSyncReadResolver.Ent(Guid id) =>
        worldReplicas.Contains(id) ? worldReplicas.Ent(id) : replicas.Ent(id);

    private void ApplyCreateRecords(uint scopeId, ref EntUpdateReader reader)
    {
        while (reader.TryReadCreate(out var record))
        {
            bool isOwner = (record.Flags & EntCreateFlags.Owner) != 0;

            if (scopeId == 0)
                worldReplicas.Create(record.Id, isOwner);
            else replicas.Create(record.Id, isOwner);
        }
    }

    private void ApplyStateRecords(
        uint scopeId,
        EntSyncCatalog catalog,
        ref EntUpdateReader reader)
    {
        while (reader.TryReadState(out var record))
        {
            if (scopeId == 0)
                ApplyWorldStateRecord(catalog, record, ref reader);
            else ApplyDimensionStateRecord(catalog, record, ref reader);
        }
    }

    private void ApplyDeleteRecords(uint scopeId, ref EntUpdateReader reader)
    {
        while (reader.TryReadDelete(out var record))
        {
            if (scopeId == 0)
                worldReplicas.Delete(record.Id);
            else replicas.Delete(record.Id);
        }
    }

    private void ApplyWorldStateRecord(
        EntSyncCatalog catalog,
        EntStateRecord record,
        ref EntUpdateReader reader)
    {
        var replica = worldReplicas[record.Id];
        bool isFullState = (record.Flags & EntStateFlags.Full) != 0;
        int pageCount = (catalog.Components.Length + EntSyncCatalog.ComponentsPerMask - 1) /
            EntSyncCatalog.ComponentsPerMask;
        Span<ulong> receivedComponents = stackalloc ulong[pageCount];
        receivedComponents.Clear();

        ApplyWorldStateComponents(catalog, replica.Ent, record.ComponentCount, receivedComponents, ref reader);

        if (isFullState)
            RemoveComponentsMissingFromFullState(catalog, replica.Ent, replica.IsOwner, receivedComponents);

        if (replica.Ent.IsUniverse)
            universe.Bind(replica.Ent);
    }

    private void ApplyDimensionStateRecord(
        EntSyncCatalog catalog,
        EntStateRecord record,
        ref EntUpdateReader reader)
    {
        var replica = replicas[record.Id];
        bool isFullState = (record.Flags & EntStateFlags.Full) != 0;

        // Remove replayed predictions before applying owner components. EndAuthoritativeUpdate
        // captures the new server state and replays actions the server has not incorporated yet.
        if (replica.IsOwner)
            inventory.BeginAuthoritativeUpdate();

        int pageCount = (catalog.Components.Length + EntSyncCatalog.ComponentsPerMask - 1) /
            EntSyncCatalog.ComponentsPerMask;
        Span<ulong> receivedComponents = stackalloc ulong[pageCount];
        receivedComponents.Clear();

        ApplyDimensionStateComponents(
            catalog,
            replica,
            record.ComponentCount,
            isFullState,
            receivedComponents,
            ref reader);

        if (isFullState)
            RemoveComponentsMissingFromFullState(catalog, replica.Ent, replica.IsOwner, receivedComponents);

        FinalizeDimensionState(record.Id, ref replica, isFullState);

        if (replica.IsOwner)
            inventory.EndAuthoritativeUpdate();
    }

    private void ApplyWorldStateComponents(
        EntSyncCatalog catalog,
        EntMutIdx ent,
        ushort count,
        scoped Span<ulong> receivedComponents,
        ref EntUpdateReader reader)
    {
        for (int i = 0; i < count; i++)
        {
            var token = reader.ReadComponent();
            var component = catalog[token.Ordinal];
            receivedComponents[token.Ordinal / EntSyncCatalog.ComponentsPerMask] |=
                1UL << (token.Ordinal % EntSyncCatalog.ComponentsPerMask);

            if (token.IsPresent)
                reader.ReadPresent(component, ent, this);
            else component.Unset(ent);
        }
    }

    private void ApplyDimensionStateComponents(
        EntSyncCatalog catalog,
        PlayerEntReplica replica,
        ushort count,
        bool isFullState,
        scoped Span<ulong> receivedComponents,
        ref EntUpdateReader reader)
    {
        for (int i = 0; i < count; i++)
        {
            var token = reader.ReadComponent();
            var component = catalog[token.Ordinal];
            receivedComponents[token.Ordinal / EntSyncCatalog.ComponentsPerMask] |=
                1UL << (token.Ordinal % EntSyncCatalog.ComponentsPerMask);

            if (token.IsPresent)
                ApplyDimensionPresentComponent(component, replica, isFullState, ref reader);
            else component.Unset(replica.Ent);
        }
    }

    private static void RemoveComponentsMissingFromFullState(
        EntSyncCatalog catalog,
        EntMutIdx ent,
        bool isOwner,
        ReadOnlySpan<ulong> receivedComponents)
    {
        // A full state is replacement state. Omitted receivable components must not survive
        // from a previous incarnation or an earlier full snapshot of the replica.
        for (int ordinal = 0; ordinal < catalog.Components.Length; ordinal++)
        {
            var component = catalog[ordinal];
            int page = ordinal / EntSyncCatalog.ComponentsPerMask;
            ulong bit = 1UL << (ordinal % EntSyncCatalog.ComponentsPerMask);

            if (CanReceive(component, isOwner) && (receivedComponents[page] & bit) == 0)
                component.Unset(ent);
        }
    }

    private void ApplyDimensionPresentComponent(
        EntSyncComponent component,
        PlayerEntReplica replica,
        bool isFullState,
        ref EntUpdateReader reader)
    {
        if (replica.IsOwner)
        {
            reader.ReadPresent(component, replica.Ent, this);
            return;
        }

        if (component.Component == DimensionComponents.Position.Component)
        {
            ApplyRemotePosition(replica.Ent, isFullState, component, ref reader);
            return;
        }

        if (component.Component == DimensionComponents.LookAt.Component)
        {
            ApplyRemoteLookAt(replica.Ent, isFullState, component, ref reader);
            return;
        }

        reader.ReadPresent(component, replica.Ent, this);
    }

    private void ApplyRemotePosition(
        EntMutIdx ent,
        bool isFullState,
        EntSyncComponent component,
        ref EntUpdateReader reader)
    {
        // The ECS component is the newest authoritative target. Presentation starts from the
        // currently displayed value so a mid-interpolation update cannot snap backward.
        bool hadPosition = ent.Has<Vec3d, DimensionComponents.Position>();
        var displayedPosition = hadPosition ? remoteInterpolation.Position(ent) : default;
        reader.ReadPresent(component, ent, this);

        if (hadPosition && !isFullState)
            remoteInterpolation.StartPosition(ent, displayedPosition);
        else remoteInterpolation.SnapPosition(ent);
    }

    private void ApplyRemoteLookAt(
        EntMutIdx ent,
        bool isFullState,
        EntSyncComponent component,
        ref EntUpdateReader reader)
    {
        bool hadLookAt = ent.Has<Vec3, DimensionComponents.LookAt>();
        var displayedLookAt = hadLookAt ? remoteInterpolation.LookAt(ent) : default;
        reader.ReadPresent(component, ent, this);

        if (hadLookAt && !isFullState)
            remoteInterpolation.StartLookAt(ent, displayedLookAt);
        else remoteInterpolation.SnapLookAt(ent);
    }

    private void FinalizeDimensionState(Guid id, ref PlayerEntReplica replica, bool isFullState)
    {
        replicas.UpdatePlayerObservation(id, ref replica);

        if (replica.IsOwner)
        {
            if (isFullState)
                replicas.MarkOwnerReady(replica.Ent);

            return;
        }

        replicas.UpdateRemoteChunkMembership(id, ref replica);
    }

    private EntSyncCatalog Catalog(uint scopeId) => scopeId == 0 ? worldCatalog : dimensionCatalog;

    private static bool CanReceive(EntSyncComponent component, bool isOwner) =>
        component.Audience == EntSyncAudience.Everyone ||
        component.Audience == (isOwner ? EntSyncAudience.Owner : EntSyncAudience.Observers);
}
