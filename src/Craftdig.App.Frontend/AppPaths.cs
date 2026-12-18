namespace Craftdig;

/// <summary>Resolves user-writable Craftdig data, save, window, and control configuration paths.</summary>
[App]
public class AppPaths
{
    private readonly GameUserPaths userPaths = new("Craftdig");

    /// <summary>Gets the per-user Craftdig root directory under <c>Documents/My Games/Craftdig</c>.</summary>
    public string GamePath => userPaths.RootDirectory;

    /// <summary>Gets the per-user Craftdig worlds save directory.</summary>
    public string SavePath => userPaths.SavesDirectory;

    /// <summary>Gets the persisted window configuration file path (<c>Window.toml</c>).</summary>
    public string WindowConfigPath => userPaths.WindowConfigPath;

    /// <summary>Gets the persisted controls configuration file path (<c>Controls.toml</c>).</summary>
    public string ControlsConfigPath => userPaths.ControlsConfigPath;
}
