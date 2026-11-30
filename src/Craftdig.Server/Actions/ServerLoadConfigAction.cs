namespace Craftdig;

[Server]
public class ServerLoadConfigAction(Log log)
{
    public ServerConfig Run(string[] args)
    {
        var roots = new List<string>
        {
            NormalizeRoot(MachineConfigDir()),
            NormalizeRoot(UserDir()),
            NormalizeRoot(ExeDir()),
            NormalizeRoot(CwdDir()),
        };

        var config = ReadConfig(roots, args, null);
        var dynamicRoot = NormalizeRoot(config.RootPath ?? CwdDir());
        roots.Add(dynamicRoot);
        return ReadConfig(roots, args, dynamicRoot);
    }

    private ServerConfig ReadConfig(List<string> roots, string[] args, string? rootPath)
    {
        var builder = new ConfigurationBuilder();

        foreach (var root in roots)
        {
            builder.AddIniFile(Path.Join(root, "Server.ini"), true);
            builder.AddJsonFile(Path.Join(root, "Server.json"), true);
        }

        builder.AddEnvironmentVariables("Craftdig_");
        builder.AddCommandLine(args);

        if (rootPath != null)
        {
            LogDiscoveredConfigs(roots);
            builder.AddInMemoryCollection(new Dictionary<string, string?> { { "RootPath", rootPath } });
        }

        return builder.Build().Get<ServerConfig>() ?? new();
    }

    private void LogDiscoveredConfigs(List<string> roots)
    {
        var seen = new HashSet<string>();

        for (int i = roots.Count - 1; i >= 0; i--)
        {
            var root = roots[i];

            if (!seen.Add(root))
                continue;

            var indent = new string(' ', (seen.Count - 1) * 2);
            var iniPath = Path.Join(root, "Server.ini");

            if (File.Exists(iniPath))
                log.Info("{0}Config {1}", indent, iniPath);

            var jsonPath = Path.Join(root, "Server.json");

            if (File.Exists(jsonPath))
                log.Info("{0}Config {1}", indent, jsonPath);
        }
    }

    private static string NormalizeRoot(string path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private static string MachineConfigDir() => OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Craftdig")
        : "/etc/craftdig";

    private static string UserDir() => Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".craftdig");
    private static string ExeDir() => AppContext.BaseDirectory;
    private static string CwdDir() => Directory.GetCurrentDirectory();
}
