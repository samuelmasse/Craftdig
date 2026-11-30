namespace Craftdig;

[World]
public class WorldComponentWriters(WorldComponentIndices indices, WorldModuleIndices moduleIndices, WorldEntIndex entIndex)
{
    private WorldComponentWriter[] writers = [];

    public WorldComponentWriter this[int index]
    {
        get
        {
            if (index >= writers.Length)
            {
                var next = new WorldComponentWriter[(int)BitOperations.RoundUpToPowerOf2((uint)(index + 1))];
                writers.CopyTo(next.AsSpan());
                writers = next;
            }

            ref var writer = ref writers[index];
            writer ??= New(indices[index]);
            return writer;
        }
    }

    private WorldComponentWriter New(EntComponent component)
    {
        if (component.ValueType == typeof(Ent[]))
            return Create(typeof(WorldComponentEntArrayWriter<>).MakeGenericType(component.NameType), moduleIndices);

        if (component.ValueType == typeof(ItemSlot[]))
            return Create(typeof(WorldComponentItemSlotArrayWriter<>).MakeGenericType(component.NameType), moduleIndices);

        if (component.ValueType.IsArray)
            return Create(typeof(WorldComponentArrayWriter<,>).MakeGenericType(component.ValueType.GetElementType()!, component.NameType));

        if (component.ValueType == typeof(Ent))
            return Create(typeof(WorldComponentEntWriter<>).MakeGenericType(component.NameType), moduleIndices);

        if (component.ValueType == typeof(ItemSlot))
            return Create(typeof(WorldComponentItemSlotWriter<>).MakeGenericType(component.NameType), moduleIndices);

        if (component.ValueType == typeof(EntMutIdx))
            return Create(typeof(WorldComponentEntMutIdxWriter<>).MakeGenericType(component.NameType), entIndex);

        return Create(typeof(WorldComponentValueWriter<,>).MakeGenericType(component.ValueType, component.NameType));
    }

    private WorldComponentWriter Create(Type type, params object[] args) =>
        (WorldComponentWriter)Activator.CreateInstance(type, args)!;
}
