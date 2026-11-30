namespace Craftdig;

public interface IEntSyncReadResolver
{
    Ent ModuleEnt(int index);
    EntMutIdx Ent(Guid id);
}
