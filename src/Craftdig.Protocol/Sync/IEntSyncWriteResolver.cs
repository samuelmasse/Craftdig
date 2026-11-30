namespace Craftdig;

public interface IEntSyncWriteResolver
{
    int ModuleIndex(Ent ent);
    Guid EntId(EntMutIdx ent);
}
