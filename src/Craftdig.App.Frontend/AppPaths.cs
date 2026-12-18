namespace Craftdig;

/// <summary>Resolves user-writable Craftdig data, save, settings, cache, window, and control configuration paths.</summary>
[App]
public class AppPaths
{
    private readonly GameUserPaths userPaths = new("Craftdig");

    /// <summary>Gets the per-user Craftdig root directory under <c>Documents/My Games/Craftdig</c>.</summary>
    public string GamePath => userPaths.RootDirectory;

    /// <summary>Gets the per-user Craftdig worlds save directory.</summary>
    public string SavePath => userPaths.SavesDirectory;

    /// <summary>Gets the machine-local cache directory for regenerable Craftdig caches.</summary>
    public string CachePath => userPaths.LocalCacheDirectory;

    /// <summary>Gets the persisted game settings file path (<c>Settings.toml</c>).</summary>
    public string SettingsPath => userPaths.SettingsPath;

    /// <summary>Gets the persisted window configuration file path (<c>Window.toml</c>).</summary>
    public string WindowConfigPath => userPaths.WindowConfigPath;

    /// <summary>Gets the persisted controls configuration file path (<c>Controls.toml</c>).</summary>
    public string ControlsConfigPath => userPaths.ControlsConfigPath;
}
