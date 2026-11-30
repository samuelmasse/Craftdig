namespace Craftdig;

[Dimension]
public class DimensionIndexedComponents(DimensionIndexedComponentsMut indexedComponents)
{
    public SavedComponentSet Set => indexedComponents.Set;
    public ReadOnlySpan<EntComponent> Components => indexedComponents.Components;
    public ReadOnlySpan<int> Indices => indexedComponents.Indices;
}
