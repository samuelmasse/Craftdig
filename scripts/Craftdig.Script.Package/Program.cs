var repositoryRoot = FindRepositoryRoot(AppContext.BaseDirectory)
    ?? FindRepositoryRoot(Environment.CurrentDirectory)
    ?? throw new InvalidOperationException("Could not locate Craftdig repository root.");

Console.WriteLine("Packaging");

var distDirectory = Path.Combine(repositoryRoot, "dist");
Console.WriteLine($"Deleting {distDirectory}");

if (Directory.Exists(distDirectory))
    Directory.Delete(distDirectory, recursive: true);

string[] serverMods = ["Craftdig.Native", "Craftdig.Native.Backend"];
string[] clientMods = [.. serverMods, "Craftdig.Native.Frontend"];

foreach (var mod in clientMods)
{
    var modProjectDirectory = Path.Combine(repositoryRoot, "src", mod);
    Console.WriteLine($"Building mod {mod}");
    RunProcess(
        new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repositoryRoot,
            ArgumentList = { "build", modProjectDirectory, "-c", "Release" }
        },
        $"Failed to build mod {mod}");
}

var runtimes = new List<(string Name, bool CompileClient, bool CompileServer)>
{
    ("win-x64", true, true),
    ("linux-x64", true, true),
    ("linux-arm64", false, true),
    ("osx-arm64", true, true)
};

var exes = new List<string>();

foreach (var (name, compileClient, compileServer) in runtimes)
{
    if (compileClient)
        exes.Add(Publish("Craftdig", "Craftdig", "Craftdig", name, clientMods));
    if (compileServer)
        exes.Add(Publish("Craftdig.Server.Cli", "CraftdigServer", "CraftdigServer", name, serverMods));
}

Console.WriteLine("Packaged");

foreach (var exe in exes)
    Console.WriteLine($"-> {exe}");

string Publish(
    string projectName,
    string outputName,
    string exeName,
    string runtime,
    string[] mods)
{
    var projectDirectory = Path.Combine(repositoryRoot, "src", projectName);
    var outputDirectory = Path.Combine(repositoryRoot, "dist", runtime, outputName);

    Console.WriteLine($"Publishing {outputName} for {runtime}");
    RunProcess(
        new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repositoryRoot,
            ArgumentList =
            {
                "publish",
                projectDirectory,
                "-c",
                "Release",
                "--self-contained",
                "-p:PublishSingleFile=true",
                "-p:PublishDocumentationFiles=false",
                "-p:IncludeNativeLibrariesForSelfExtract=true",
                "-p:DebugType=embedded",
                "-r",
                runtime,
                "-o",
                outputDirectory
            }
        },
        $"Failed to publish {outputName} for {runtime}");

    CopyResourcesAndMods(projectName, outputDirectory, mods);

    var extension = runtime.StartsWith("win") ? ".exe" : "";
    return Path.Combine(outputDirectory, $"{exeName}{extension}");
}

void CopyResourcesAndMods(string projectName, string outputDirectory, string[] mods)
{
    var projectResourceDirectory = Path.Combine(repositoryRoot, "res", projectName);

    if (Directory.Exists(projectResourceDirectory))
        CopyDirectory(projectResourceDirectory, outputDirectory);

    foreach (var mod in mods)
    {
        var dll = Path.Combine(repositoryRoot, "bin", mod, "Release", $"{mod}.dll");
        var modOutputDirectory = Path.Combine(outputDirectory, "Mods", mod);
        Directory.CreateDirectory(modOutputDirectory);
        File.Copy(dll, Path.Combine(modOutputDirectory, $"{mod}.dll"), overwrite: true);

        var modResourceDirectory = Path.Combine(repositoryRoot, "res", mod);

        if (Directory.Exists(modResourceDirectory))
            CopyDirectory(modResourceDirectory, modOutputDirectory);
    }

    File.WriteAllLines(Path.Combine(outputDirectory, "Load.txt"), mods);
}

string? FindRepositoryRoot(string start)
{
    var current = new DirectoryInfo(Path.GetFullPath(start));

    while (current != null)
    {
        if (Directory.Exists(Path.Combine(current.FullName, ".git")) || File.Exists(Path.Combine(current.FullName, ".git")))
            return current.FullName;

        current = current.Parent;
    }

    return null;
}

void RunProcess(ProcessStartInfo startInfo, string failureMessage)
{
    using var process = Process.Start(startInfo)
        ?? throw new InvalidOperationException($"Failed to start {startInfo.FileName}.");
    process.WaitForExit();

    if (process.ExitCode != 0)
        throw new InvalidOperationException($"{failureMessage}. Exit code: {process.ExitCode}.");
}

void CopyDirectory(string sourceDirectory, string destinationDirectory)
{
    Directory.CreateDirectory(destinationDirectory);

    foreach (var file in Directory.EnumerateFiles(sourceDirectory))
        File.Copy(file, Path.Combine(destinationDirectory, Path.GetFileName(file)), overwrite: true);

    foreach (var directory in Directory.EnumerateDirectories(sourceDirectory))
        CopyDirectory(directory, Path.Combine(destinationDirectory, Path.GetFileName(directory)));
}
