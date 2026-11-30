namespace Craftdig;

public abstract class EntSyncCatalog
{
    public const int ComponentsPerMask = sizeof(ulong) * 8;

    private readonly EntSyncComponent[] components;
    private readonly ulong schemaHash;

    protected EntSyncCatalog(Type groupType)
    {
        var sourceType = (Type)groupType.GetProperty(nameof(IComponentGroup.SourceInterfaceType))!.GetValue(null)!;
        var entries = new List<(PropertyInfo Property, Type NameType, SyncedAttribute Attribute)>();

        foreach (var property in sourceType.GetProperties())
        {
            var attribute = property.GetCustomAttribute<SyncedAttribute>();

            if (attribute != null)
                entries.Add((property, groupType.GetNestedType(property.Name)!, attribute));
        }

        entries.Sort((a, b) => string.CompareOrdinal(a.NameType.FullName, b.NameType.FullName));
        components = new EntSyncComponent[entries.Count];

        for (ushort i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            components[i] = Create(
                new(entry.Property.PropertyType, entry.NameType, false),
                i,
                entry.Attribute.Audience,
                entry.Attribute.MaximumCount);
        }

        schemaHash = Hash(components);
    }

    public ReadOnlySpan<EntSyncComponent> Components => components;
    public ulong SchemaHash => schemaHash;
    public EntSyncComponent this[int ordinal] => components[ordinal];

    public EntSyncComponent this[EntComponent component]
    {
        get
        {
            int index = 0;

            while (components[index].Component != component)
                index++;

            return components[index];
        }
    }

    private EntSyncComponent Create(
        EntComponent component,
        ushort ordinal,
        EntSyncAudience audience,
        int maximumCount)
    {
        Type type;

        if (component.ValueType == typeof(Ent))
            type = typeof(EntSyncModuleComponent<>).MakeGenericType(component.NameType);
        else if (component.ValueType == typeof(EntMutIdx))
            type = typeof(EntSyncEntComponent<>).MakeGenericType(component.NameType);
        else if (component.ValueType == typeof(ItemSlot))
            type = typeof(EntSyncItemSlotComponent<>).MakeGenericType(component.NameType);
        else if (component.ValueType == typeof(Ent[]))
            type = typeof(EntSyncModuleArrayComponent<>).MakeGenericType(component.NameType);
        else if (component.ValueType == typeof(EntMutIdx[]))
            type = typeof(EntSyncEntArrayComponent<>).MakeGenericType(component.NameType);
        else if (component.ValueType == typeof(ItemSlot[]))
            type = typeof(EntSyncItemSlotArrayComponent<>).MakeGenericType(component.NameType);
        else if (component.ValueType.IsArray)
            type = typeof(EntSyncUnmanagedArrayComponent<,>).MakeGenericType(component.ValueType.GetElementType()!, component.NameType);
        else type = typeof(EntSyncUnmanagedComponent<,>).MakeGenericType(component.ValueType, component.NameType);

        bool isArray = component.ValueType.IsArray;

        if (isArray && maximumCount <= 0)
            throw new InvalidOperationException($"Synced array {component} requires an explicit maximum count.");

        if (!isArray && maximumCount != 0)
            throw new InvalidOperationException($"Synced value {component} cannot declare a maximum count.");

        return (EntSyncComponent)Activator.CreateInstance(type, component, ordinal, audience, maximumCount)!;
    }

    private static ulong Hash(ReadOnlySpan<EntSyncComponent> values)
    {
        var hasher = new XxHash3();
        Span<byte> intBytes = stackalloc byte[sizeof(int)];
        Span<byte> singleByte = stackalloc byte[1];

        foreach (var value in values)
        {
            hasher.Append(MemoryMarshal.AsBytes(value.Component.NameType.FullName!.AsSpan()));
            singleByte[0] = 0xFF;
            hasher.Append(singleByte);
            hasher.Append(MemoryMarshal.AsBytes(value.Component.ValueType.FullName!.AsSpan()));
            hasher.Append(singleByte);
            singleByte[0] = (byte)value.Audience;
            hasher.Append(singleByte);
            BinaryPrimitives.WriteInt32LittleEndian(intBytes, value.ElementSize);
            hasher.Append(intBytes);
            BinaryPrimitives.WriteInt32LittleEndian(intBytes, value.MaximumCount);
            hasher.Append(intBytes);
        }

        return hasher.GetCurrentHashAsUInt64();
    }
}
