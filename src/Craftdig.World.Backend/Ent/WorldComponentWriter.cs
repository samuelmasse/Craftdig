namespace Craftdig;

public abstract class WorldComponentWriter
{
    public abstract bool Has(Ent ent);
    public abstract void Copy(Ent source, EntMutIdx destination);
    public abstract int Measure(Ent ent);
    public abstract bool CanRead(ReadOnlySpan<byte> data);
    public abstract void Write(Ent ent, Span<byte> buffer);
    public abstract void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer);
    public abstract void WritePloc(EntMutIdx ent, ComponentPloc? index);
    public abstract ComponentPloc? ReadPloc(Ent ent);
}

public abstract class SavedComponentWriter<T, N> : WorldComponentWriter
{
    public override bool Has(Ent ent) => ent.Has<T, N>();
    public override void Copy(Ent source, EntMutIdx destination) => destination.Set<T, N>(source.Get<T, N>()!);
}

[World]
public class WorldComponentWriter<T, N>() : SavedComponentWriter<T, N> where T : unmanaged
{
    public override int Measure(Ent ent) => Unsafe.SizeOf<T>();
    public override bool CanRead(ReadOnlySpan<byte> data) => data.Length == Unsafe.SizeOf<T>();

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var value = ent.Get<T, N>();
        MemoryMarshal.Write(buffer, in value);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        var value = MemoryMarshal.Read<T>(buffer);
        ent.Set<T, N>(value);
    }

    public override void WritePloc(EntMutIdx ent, ComponentPloc? index) =>
        ent.Set<ComponentPloc?, WorldComponentWriter<T, N>>(index);
    public override ComponentPloc? ReadPloc(Ent ent) =>
        ent.Get<ComponentPloc?, WorldComponentWriter<T, N>>();
}

[World]
public class WorldComponentEntWriter<N>(WorldModuleIndices indices) : SavedComponentWriter<Ent, N>
{
    public override bool CanRead(ReadOnlySpan<byte> data) =>
        data.Length == Unsafe.SizeOf<Guid>() || (data.Length == sizeof(int) && indices.Contains(MemoryMarshal.Read<int>(data)));

    public override int Measure(Ent ent)
    {
        var val = ent.Get<Ent, N>();
        if (val.ModuleName != null)
            return sizeof(int);
        else return Unsafe.SizeOf<Guid>();
    }

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var val = ent.Get<Ent, N>();
        if (val.ModuleName != null)
            MemoryMarshal.Write(buffer, indices[val]);
        else MemoryMarshal.Write(buffer, val.Id);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length == sizeof(int))
        {
            int index = MemoryMarshal.Read<int>(buffer);
            ent.Set<Ent, N>(indices[index]);
        }
        else
        {
            // TODO
        }
    }

    public override void WritePloc(EntMutIdx ent, ComponentPloc? index) =>
        ent.Set<ComponentPloc?, WorldComponentEntWriter<N>>(index);
    public override ComponentPloc? ReadPloc(Ent ent) =>
        ent.Get<ComponentPloc?, WorldComponentEntWriter<N>>();
}

[World]
public class WorldComponentEntMutIdxWriter<N>(WorldEntIndex entIndex) : SavedComponentWriter<EntMutIdx, N>
{
    public override int Measure(Ent ent) => Unsafe.SizeOf<Guid>();
    public override bool CanRead(ReadOnlySpan<byte> data) => data.Length == Unsafe.SizeOf<Guid>() && entIndex.TryGet(new Guid(data), out _);

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var val = ent.Get<EntMutIdx, N>();
        MemoryMarshal.Write(buffer, val.Id);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        var id = MemoryMarshal.Read<Guid>(buffer);
        ent.Set<EntMutIdx, N>(entIndex[id]);
    }

    public override void WritePloc(EntMutIdx ent, ComponentPloc? index) =>
        ent.Set<ComponentPloc?, WorldComponentEntMutIdxWriter<N>>(index);
    public override ComponentPloc? ReadPloc(Ent ent) =>
        ent.Get<ComponentPloc?, WorldComponentEntMutIdxWriter<N>>();
}

[World]
public class WorldComponentArrayWriter<T, N>() : SavedComponentWriter<T[]?, N> where T : unmanaged
{
    public override bool CanRead(ReadOnlySpan<byte> data) => HasArrayLength(data, Unsafe.SizeOf<T>());

    protected bool HasArrayLength(ReadOnlySpan<byte> data, int itemSize)
    {
        if (data.Length < sizeof(int))
            return false;

        int count = MemoryMarshal.Read<int>(data);
        return count == -1 ? data.Length == sizeof(int) : count >= 0 && sizeof(int) + (long)count * itemSize == data.Length;
    }

    public override int Measure(Ent ent)
    {
        var values = ent.Get<T[]?, N>();
        return sizeof(int) + (values?.Length ?? 0) * Unsafe.SizeOf<T>();
    }

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var values = ent.Get<T[]?, N>();

        if (values != null)
        {
            MemoryMarshal.Write(buffer, values.Length);
            MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(buffer[sizeof(int)..]);
        }
        else MemoryMarshal.Write(buffer, -1);
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        int count = MemoryMarshal.Read<int>(buffer);
        if (count >= 0)
        {
            var values = new T[count];
            var bytes = MemoryMarshal.AsBytes(values.AsSpan());
            buffer[sizeof(int)..].CopyTo(bytes);
            ent.Set<T[]?, N>(values);
        }
        else ent.Set<T[]?, N>(null);
    }

    public override void WritePloc(EntMutIdx ent, ComponentPloc? index) =>
        ent.Set<ComponentPloc?, WorldComponentArrayWriter<T, N>>(index);
    public override ComponentPloc? ReadPloc(Ent ent) =>
        ent.Get<ComponentPloc?, WorldComponentArrayWriter<T, N>>();
}

[World]
public class WorldModuleArrayWriter<N>(WorldModuleIndices indices) : WorldComponentArrayWriter<Ent, N>
{
    public override bool CanRead(ReadOnlySpan<byte> data)
    {
        if (!HasArrayLength(data, sizeof(int)))
            return false;

        foreach (int index in MemoryMarshal.Cast<byte, int>(data[sizeof(int)..]))
            if (index != 0 && !indices.Contains(index))
                return false;

        return true;
    }

    public override int Measure(Ent ent) => sizeof(int) * (1 + (ent.Get<Ent[]?, N>()?.Length ?? 0));

    public override void Write(Ent ent, Span<byte> buffer)
    {
        var values = ent.Get<Ent[]?, N>();
        var slots = MemoryMarshal.Cast<byte, int>(buffer);
        slots[0] = values?.Length ?? -1;
        if (values == null)
            return;
        for (int i = 0; i < values.Length; i++)
            slots[i + 1] = values[i] == default ? 0 : indices[values[i]];
    }

    public override void Read(EntMutIdx ent, ReadOnlySpan<byte> buffer)
    {
        var slots = MemoryMarshal.Cast<byte, int>(buffer);
        int count = slots[0];
        if (count == -1)
        {
            ent.Set<Ent[]?, N>(null);
            return;
        }
        if (count < 0 || buffer.Length != sizeof(int) * (1L + count))
            throw new InvalidDataException("Expected an inventory array of saved module indices.");
        var values = new Ent[count];
        for (int i = 0; i < count; i++)
            if (slots[i + 1] != 0)
                values[i] = indices[slots[i + 1]];
        ent.Set<Ent[]?, N>(values);
    }
}
