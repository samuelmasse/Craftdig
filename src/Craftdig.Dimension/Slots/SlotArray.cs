namespace Craftdig;

public abstract class SlotArray
{
    public abstract ItemSlot this[int index] { get; set; }
    public abstract void CopyTo(Span<ItemSlot> target);
    public abstract void CopyFrom(ReadOnlySpan<ItemSlot> source);
}

public class SlotArray<C, E, D>(IEntMut ent, int length) : SlotArray
{
    public override ItemSlot this[int index]
    {
        get
        {
            var counts = ent.Get<int[]?, C>();
            var ents = ent.Get<Ent[]?, E>();
            if (counts == null || ents == null)
                return default;

            return new(ents[index], counts[index], ent.Get<int[]?, D>()?[index] ?? 0);
        }
        set
        {
            var current = this[index];

            if (value.Item != current.Item || value.Count != current.Count)
            {
                var counts = ent.Get<int[]?, C>() ?? new int[length];
                var ents = ent.Get<Ent[]?, E>() ?? new Ent[length];
                ents[index] = value.Item;
                counts[index] = value.Count;
                ent.Set<int[]?, C>(counts);
                ent.Set<Ent[]?, E>(ents);
            }

            if (value.Damage != current.Damage)
            {
                var damage = ent.Get<int[]?, D>() ?? new int[length];
                damage[index] = value.Damage;
                ent.Set<int[]?, D>(damage);
            }
        }
    }

    public override void CopyTo(Span<ItemSlot> target)
    {
        var items = ent.Get<Ent[]?, E>();
        var counts = ent.Get<int[]?, C>();

        if (items == null || counts == null)
        {
            target.Clear();
            return;
        }

        var damage = ent.Get<int[]?, D>();

        int count = Math.Min(target.Length, Math.Min(counts.Length, items.Length));
        target[count..].Clear();

        for (int i = 0; i < count; i++)
            target[i] = new(items[i], counts[i], damage != null && i < damage.Length ? damage[i] : 0);
    }

    public override void CopyFrom(ReadOnlySpan<ItemSlot> source)
    {
        var items = ent.Get<Ent[]?, E>();
        var counts = ent.Get<int[]?, C>();
        var damage = ent.Get<int[]?, D>();

        if (items?.Length != length)
            items = new Ent[length];

        if (counts?.Length != length)
            counts = new int[length];

        if (damage != null && damage.Length != length)
            damage = new int[length];

        for (int i = 0; i < source.Length; i++)
        {
            var slot = source[i];
            items[i] = slot.Item;
            counts[i] = slot.Count;

            if (damage != null || slot.Damage != 0)
            {
                damage ??= new int[length];
                damage[i] = slot.Damage;
            }
        }

        ent.Set<Ent[]?, E>(items);
        ent.Set<int[]?, C>(counts);

        if (damage != null)
            ent.Set<int[]?, D>(damage);
    }
}
