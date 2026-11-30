namespace Craftdig;

[World]
public class WorldComponentIndices(WorldComponentIndicesMut indices)
{
    public int this[EntComponent index] => indices[index];
    public EntComponent this[int index] => indices[index];

    public bool TryGet(int index, out EntComponent component) => indices.TryGet(index, out component);
}
