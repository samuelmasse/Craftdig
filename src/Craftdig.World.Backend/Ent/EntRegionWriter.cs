namespace Craftdig;

public class EntRegionWriter(
    SavedComponentSet indexed,
    WorldSavedComponents components,
    BucketLayout buckets,
    TimedRegionFileHandles handles,
    EntRegionStates states,
    Func<EntMutIdx, Vec2i> getRloc,
    Func<EntMutIdx, bool>? tryWriteExternal)
{
    private readonly ArrayBufferWriter<byte> buffer = new();

    public void Write(EntMutIdx ent)
    {
        if (tryWriteExternal != null && tryWriteExternal(ent))
            return;

        var rloc = getRloc(ent);
        var ploc = ent.Ploc;

        if (ploc == null)
            AddToRegion(ent, rloc);
        else if (ploc.Value.Rloc == rloc)
            UpdateInRegion(ent, rloc, ploc.Value);
        else MoveToRegion(ent, rloc);
    }

    public void Erase(EntMutIdx ent)
    {
        // Teardown still needs the intact Ploc; clearing the component belongs to the Ent lifetime operation.
        if (ent.Ploc is { } ploc)
        {
            RemoveSlot(ploc);
            states[ploc.Rloc].Ents.Remove(ent);
        }
    }

    private void AddToRegion(EntMutIdx ent, Vec2i rloc)
    {
        var region = states[rloc];
        int size = Unsafe.SizeOf<Guid>() + components.Measure(ent, indexed.Indices);

        int bucket = buckets.BestFit(size);
        int bucketSize = buckets.Sizes[bucket];
        int offset = region.FreeMap.Alloc(bucket);

        var span = buffer.GetSpan(bucketSize)[..bucketSize];
        span.Clear();
        MemoryMarshal.Write(span, ent.Id);
        components.Write(ent, indexed.Indices, span, Unsafe.SizeOf<Guid>(), true);

        var handle = handles.OpenForWrite(region.Files.Buckets[bucket]);
        RandomAccess.Write(handle, span, (long)offset * bucketSize);

        region.Ents.Add(ent);
        ent.Ploc = new(rloc, (byte)bucket, offset, size);
    }

    private void UpdateInRegion(EntMutIdx ent, Vec2i rloc, EntPloc ploc)
    {
        var dirty = ent.DirtyComponents;

        if (dirty == null)
            return;

        if (!TryUpdateComponentsInPlace(ent, rloc, ploc, dirty))
            MoveToRegion(ent, rloc);
    }

    private bool TryUpdateComponentsInPlace(EntMutIdx ent, Vec2i rloc, EntPloc ploc, ulong[] dirty)
    {
        for (int i = 0; i < dirty.Length; i++)
        {
            ulong bits = dirty[i];
            int offset = i * 64;

            while (bits != 0)
            {
                int bit = BitOperations.TrailingZeroCount(bits);
                int index = offset + bit;
                bits &= bits - 1;

                if (!TryUpdateComponentInPlace(ent, rloc, ref ploc, index))
                    return false;
            }
        }

        return true;
    }

    private bool TryUpdateComponentInPlace(EntMutIdx ent, Vec2i rloc, ref EntPloc ploc, int index)
    {
        var region = states[rloc];
        int bucketSize = buckets.Sizes[ploc.Bucket];
        var writer = components.Writers[index];
        var cploc = writer.ReadPloc(ent);

        if (cploc == null)
        {
            if (!writer.Has(ent))
                return true; // Component was set and unset within the same tick.

            return TryAppendInPlace(ent, region, ref ploc, bucketSize, index, writer);
        }

        if (!writer.Has(ent))
            return false;

        int size = writer.Measure(ent);

        if (size != cploc.Value.Size)
            return false;

        var handle = handles.OpenForWrite(region.Files.Buckets[ploc.Bucket]);
        var span = buffer.GetSpan(size)[..size];
        writer.Write(ent, span);
        RandomAccess.Write(handle, span, (long)ploc.Index * bucketSize + cploc.Value.Offset);
        return true;
    }

    private bool TryAppendInPlace(
        EntMutIdx ent,
        EntRegionState region,
        ref EntPloc ploc,
        int bucketSize,
        int index,
        WorldComponentWriter writer)
    {
        int size = writer.Measure(ent);
        int totalSize = size + sizeof(int) * 2;

        if (bucketSize - ploc.Size < totalSize)
            return false;

        var handle = handles.OpenForWrite(region.Files.Buckets[ploc.Bucket]);
        var span = buffer.GetSpan(totalSize)[..totalSize];
        BinaryPrimitives.WriteInt32LittleEndian(span, index);
        BinaryPrimitives.WriteInt32LittleEndian(span[sizeof(int)..], size);
        writer.Write(ent, span[(sizeof(int) * 2)..]);
        RandomAccess.Write(handle, span, (long)ploc.Index * bucketSize + ploc.Size);

        writer.WritePloc(ent, new(ploc.Size + sizeof(int) * 2, size));
        ploc = ploc with { Size = ploc.Size + totalSize };
        ent.Ploc = ploc;
        return true;
    }

    private void RemoveSlot(EntPloc ploc)
    {
        var region = states[ploc.Rloc];
        int bucketSize = buckets.Sizes[ploc.Bucket];
        var handle = handles.OpenForWrite(region.Files.Buckets[ploc.Bucket]);

        var span = buffer.GetSpan(ploc.Size)[..ploc.Size];
        span.Clear();
        RandomAccess.Write(handle, span, (long)ploc.Index * bucketSize);

        region.FreeMap.Free(ploc.Bucket, ploc.Index);
    }

    private void MoveToRegion(EntMutIdx ent, Vec2i next)
    {
        var previous = ent.Ploc;
        AddToRegion(ent, next);

        if (previous is { } old)
        {
            RemoveSlot(old);

            if (old.Rloc != next)
                states[old.Rloc].Ents.Remove(ent);
        }
    }
}
