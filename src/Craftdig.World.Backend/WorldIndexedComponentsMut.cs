namespace Craftdig;

[World]
public class WorldIndexedComponentsMut(WorldComponentIndicesFile componentIndicesFile, WorldComponentIndicesMut componentIndices)
{
    private readonly SavedComponentSet set = new(componentIndicesFile, componentIndices);

    public SavedComponentSet Set => set;
    public ReadOnlySpan<EntComponent> Components => set.Components;
    public ReadOnlySpan<int> Indices => set.Indices;

    public void AddSaved<T>() where T : IComponentGroup => set.AddSaved<T>();
}
