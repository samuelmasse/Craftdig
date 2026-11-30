namespace Craftdig;

public class SavedComponentSet(WorldComponentIndicesFile componentIndicesFile, WorldComponentIndicesMut componentIndices)
{
    private readonly List<EntComponent> list = [];
    private readonly List<int> indices = [];
    private readonly HashSet<EntComponent> set = [];

    public ReadOnlySpan<EntComponent> Components => CollectionsMarshal.AsSpan(list);
    public ReadOnlySpan<int> Indices => CollectionsMarshal.AsSpan(indices);

    public void AddSaved<T>() where T : IComponentGroup
    {
        var groupType = typeof(T);
        var interfaceType = T.SourceInterfaceType;
        var savedProperties = new HashSet<string>(StringComparer.Ordinal);

        foreach (var property in interfaceType.GetProperties())
        {
            if (property.IsDefined(typeof(SavedAttribute)) && !savedProperties.Add(property.Name))
                throw new InvalidOperationException($"Duplicate saved property '{property.Name}' on {interfaceType.Name}.");
        }

        foreach (var nested in groupType.GetNestedTypes(BindingFlags.Public))
        {
            if (!typeof(IComponent).IsAssignableFrom(nested) || !savedProperties.Contains(nested.Name))
                continue;

            var component = (EntComponent)nested.GetProperty(nameof(IComponent.Component))!.GetValue(null)!;
            Add(component);
        }

        componentIndicesFile.Flush();
    }

    private void Add(EntComponent component)
    {
        if (!set.Add(component))
            return;

        int index = componentIndicesFile.GetOrAdd(component.NameType.Name);

        if (componentIndices.TryGet(index, out var existing) && existing != component)
            throw new InvalidOperationException(
                $"Saved component name collision on '{component.NameType.Name}' between {existing} and {component}.");

        list.Add(component);
        componentIndices.Add(component, index);
        indices.Add(index);
    }
}
