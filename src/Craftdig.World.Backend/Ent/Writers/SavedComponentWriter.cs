namespace Craftdig;

public abstract class SavedComponentWriter<T, N> : WorldComponentWriter where N : IComponent
{
    public override bool Has(Ent ent) => ent.Has<T, N>();
    public override void Copy(Ent source, EntMutIdx destination) => destination.Set<T, N>(source.Get<T, N>()!);

    public override void WritePloc(EntMutIdx ent, ComponentPloc? index) =>
        ent.Set<ComponentPloc?, SavedComponentWriter<T, N>>(index);

    public override ComponentPloc? ReadPloc(Ent ent) =>
        ent.Get<ComponentPloc?, SavedComponentWriter<T, N>>();

    public override void Track(EntIdxContext context, EntPersister persister, int index) =>
        context.OnChange<T, N>((ent, in _) => persister.MarkDirty(ent, index));
}
