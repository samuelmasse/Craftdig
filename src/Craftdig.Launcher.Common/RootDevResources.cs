namespace Craftdig;

[Root]
public class RootDevResources
{
    private readonly string resources = FindResources();

    public string Project(string name) => Path.Join(resources, name);

    public ModEntry Mod<T>() where T : IModLoader => new(typeof(T), Project(typeof(T).Assembly.GetName().Name!));

    private static string FindResources()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (Path.Exists(Path.Join(directory.FullName, ".git")))
                return Path.Join(directory.FullName, "res");
        }

        throw new DirectoryNotFoundException("Could not locate the Craftdig checkout containing the development launcher.");
    }
}
