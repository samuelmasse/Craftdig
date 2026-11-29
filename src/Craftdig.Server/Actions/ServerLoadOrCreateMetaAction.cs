namespace Craftdig;

[Server]
public class ServerLoadOrCreateMetaAction(
    ModuleEnts ents,
    ModuleWriteWorldMetaAction writeWorldMetaAction,
    ModuleReadWorldMetaAction readWorldMetaAction,
    WorldScope scope,
    WorldSaveSession session,
    WorldPaths paths)
{
    public void Run()
    {
        if (!Directory.Exists(paths.Root))
        {
            int seed = new Random().Next();
            var gameModes = ents.Where(x => x.IsGameMode).OrderBy(x => x.Order).ToArray();
            var difficulties = ents.Where(x => x.IsDifficulty).OrderBy(x => x.Order).ToArray();
            writeWorldMetaAction.Create(new("Server", seed, gameModes[0], difficulties[0]), paths);
        }

        session.Open();
        scope.Add(readWorldMetaAction.Read(paths));
    }
}
