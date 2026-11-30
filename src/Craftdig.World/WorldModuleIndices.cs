namespace Craftdig;

[World]
public class WorldModuleIndices(WorldModuleIndicesMut indices)
{
    public int this[Ent block] => indices[block];
    public Ent this[int index] => indices[index];

    public bool Contains(int index) => indices.Contains(index);
}
