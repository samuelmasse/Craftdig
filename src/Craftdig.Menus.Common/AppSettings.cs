namespace Craftdig;

/// <summary>Reads and persists Craftdig UI scale and render distance under <c>Settings.toml</c>.</summary>
[App]
public class AppSettings
{
    private readonly Log log;
    private readonly RootUi ui;
    private readonly RootScreen screen;
    private readonly AppRenderDistance renderDistance;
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
        file = paths.SettingsPath;
        Load();
    }

    public float Scale
    {
        get => data.Scale ?? ui.Scale.Scale;
        set => Apply(data with { Scale = value }, true);
    }

    public bool Vsync
    {
        get => screen.VSyncMode == VSyncMode.On;
        set => screen.VSyncMode = value ? VSyncMode.On : VSyncMode.Off;
    }

    public bool Fullscreen
    {
        get => screen.IsFullscreen;
        set => screen.IsFullscreen = value;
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
            var loaded = Parse(File.ReadAllText(file));
            Apply(loaded, false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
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

        if (RenderDistance != old.RenderDistance)
            renderDistance.Far = RenderDistance;
    }

    private void Save()
    {
        var sb = new StringBuilder();

        if (data.Scale is { } scale)
            sb.Append("Scale = ").AppendLine(scale.ToString("G9", CultureInfo.InvariantCulture));

        if (data.RenderDistance is { } distance)
            sb.Append("RenderDistance = ").AppendLine(distance.ToString(CultureInfo.InvariantCulture));

        AtomicFile.WriteAllText(file, sb.ToString());
    }

    private static SettingsData Parse(string text)
    {
        float? scale = null;
        int? renderDistance = null;

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();

            if (line.Length == 0 || line[0] == '#')
                continue;

            var eq = line.IndexOf('=');

            if (eq <= 0)
                continue;

            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim();

            if (key == "Scale" && float.TryParse(value, CultureInfo.InvariantCulture, out var parsedScale) && float.IsFinite(parsedScale))
                scale = parsedScale;
            else if (key == "RenderDistance" && int.TryParse(value, CultureInfo.InvariantCulture, out var parsedDistance))
                renderDistance = parsedDistance;
        }

        return new() { Scale = scale, RenderDistance = renderDistance };
    }

    private record SettingsData
    {
        public float? Scale { get; set; }
        public int? RenderDistance { get; set; }
    }
}
