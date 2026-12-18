namespace Craftdig;

/// <summary>Packaging specification for Craftdig desktop client, dedicated server, and built-in mods.</summary>
public static class CraftdigPackage
{
    private static readonly GameModSpec[] ServerMods =
    [
        GameModSpec.Project("Craftdig.Native"),
        GameModSpec.Project("Craftdig.Native.Backend"),
    ];

    private static readonly GameModSpec[] ClientMods =
    [
        .. ServerMods,
        GameModSpec.Project("Craftdig.Native.Frontend"),
    ];

    /// <summary>Creates the Craftdig packaging specification.</summary>
    public static GamePackageSpec Create() => new("Craftdig",
    [
        GameArtifactSpec.Desktop("Craftdig", "src/Craftdig/Craftdig.csproj") with
        {
            ResourceDirectory = "res/Craftdig",
            Mods = ClientMods,
        },
        GameArtifactSpec.Server("CraftdigServer", "src/Craftdig.Server.Cli/Craftdig.Server.Cli.csproj") with
        {
            ResourceDirectory = "res/Craftdig.Server.Cli",
            Mods = ServerMods,
        },
    ]);
}
