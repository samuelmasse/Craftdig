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
    public abstract void Track(EntIdxContext context, EntPersister persister, int index);
}
