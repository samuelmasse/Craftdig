namespace Craftdig;

[World]
public class WorldIndexedComponents(WorldIndexedComponentsMut indexedComponents)
{
    public SavedComponentSet Set => indexedComponents.Set;
    public ReadOnlySpan<EntComponent> Components => indexedComponents.Components;
    public ReadOnlySpan<int> Indices => indexedComponents.Indices;
}
