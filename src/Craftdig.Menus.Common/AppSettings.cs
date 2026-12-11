namespace Craftdig;

[App]
public class AppSettings
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly Log log;
    private readonly RootUi ui;
    private readonly RootScreen screen;
    private readonly AppRenderDistance renderDistance;
    private readonly AppPaths paths;
    private readonly string file;
    private SettingsData data = new();

    public AppSettings(
        Log log,
        RootUi ui,
        RootScreen screen,
        AppRenderDistance renderDistance,
        AppPaths paths)
    {
        this.log = log;
        this.ui = ui;
        this.screen = screen;
        this.renderDistance = renderDistance;
        this.paths = paths;
        file = Path.Join(paths.GamePath, "Settings.json");

        Load();
    }

    public float Scale
    {
        get => data.Scale ?? ui.Scale.Scale;
        set => Apply(data with { Scale = value }, true);
    }

    public bool Vsync
    {
        get => data.Vsync ?? screen.VSyncMode == VSyncMode.On;
        set => Apply(data with { Vsync = value }, true);
    }

    public bool Fullscreen
    {
        get => data.Fullscreen ?? screen.IsFullscreen;
        set => Apply(data with { Fullscreen = value }, true);
    }

    public int RenderDistance
    {
        get => data.RenderDistance ?? renderDistance.Far;
        set => Apply(data with { RenderDistance = value }, true);
    }

    private void Load()
    {
        if (!File.Exists(file))
            return;

        try
        {
            var json = File.ReadAllText(file);
            var loaded = JsonSerializer.Deserialize<SettingsData>(json);

            if (loaded != null)
                Apply(loaded, false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            log.Warn("Could not read settings from {0}: {1}", file, e.Message);
        }
    }

    private void Apply(SettingsData value, bool persist)
    {
        var old = data;
        data = value;

        if (persist)
            Save();

        if (Scale != old.Scale)
            ui.Scale.Scale = Scale;

        if (Vsync != old.Vsync)
            screen.VSyncMode = Vsync ? VSyncMode.On : VSyncMode.Off;

        if (Fullscreen != old.Fullscreen)
            screen.IsFullscreen = Fullscreen;

        if (RenderDistance != old.RenderDistance)
            renderDistance.Far = RenderDistance;
    }

    private void Save()
    {
        Directory.CreateDirectory(paths.GamePath);
        File.WriteAllText(file, JsonSerializer.Serialize(data, SerializerOptions));
    }

    private record class SettingsData
    {
        public float? Scale { get; set; }
        public bool? Vsync { get; set; }
        public bool? Fullscreen { get; set; }
        public int? RenderDistance { get; set; }
    }
}
