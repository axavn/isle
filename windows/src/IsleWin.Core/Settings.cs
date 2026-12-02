using System.Text.Json;
using System.Text.Json.Serialization;

namespace IsleWin.Core;

/// Isle's settings (AppSettings.swift), the ones the Windows port has so far, in `~/.isle/settings.json`.
/// Keys keep the macOS names. Defaults are his: Pomodoro off (it's opt-in), its fanfare on; the Claude
/// alert and done sounds off; the panel black, the notch glow on. The Settings window edits these.
public sealed class IsleSettings
{
    public PomodoroSettings Pomodoro { get; set; } = new();
    public SoundSettings Sounds { get; set; } = new();
    /// Isle's `panelBackground`: "black" (the default), "glass" or "prism". Read with `Background`.
    public string PanelBackground { get; set; } = "black";
    /// Isle's `panelNotchGlow`, on by default. He draws it only on a display with a camera notch, so on
    /// Windows it is kept and shown but never drawn.
    public bool PanelNotchGlow { get; set; } = true;

    /// The stored background, read back as his `PanelBackground.stored` does: his retired "smoked" and "fade"
    /// are Glass; anything else unknown is Black, so nobody's panel changes unless they ask for it.
    [JsonIgnore] public PanelBackground Background => PanelBackground switch
    {
        "glass" or "smoked" or "fade" => Core.PanelBackground.Glass,
        "prism" => Core.PanelBackground.Prism,
        _ => Core.PanelBackground.Black,
    };

    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    static IsleSettings? _current;
    [JsonIgnore] public string? Path { get; private set; }

    /// Raised (on the saving thread) after any Save.
    public static event Action? Changed;

    public static IsleSettings Current => _current ??= Load(System.IO.Path.Combine(IslePaths.Default.Root, "settings.json"));

    public static IsleSettings Load(string path)
    {
        IsleSettings s;
        try { s = File.Exists(path) ? JsonSerializer.Deserialize<IsleSettings>(AtomicFile.ReadAllText(path), Json) ?? new() : new(); }
        catch { s = new(); } // a broken file falls back to the defaults rather than stopping the app
        s.Path = path;
        return s;
    }

    public void Save()
    {
        if (Path == null) return;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            AtomicFile.WriteAllText(Path, JsonSerializer.Serialize(this, Json));
        }
        catch { }
        Changed?.Invoke();
    }
}

/// What the open panel is drawn on (his PanelBackground.swift): flat black, frosted glass, or a clear lens.
public enum PanelBackground { Black, Glass, Prism }

public static class PanelBackgrounds
{
    public static string Key(PanelBackground b) => b.ToString().ToLowerInvariant();
    public static string Title(PanelBackground b) => b.ToString();
    /// His captions, word for word.
    public static string Subtitle(PanelBackground b) => b switch
    {
        PanelBackground.Glass => "Frosted glass when open, darkened over bright windows so text stays readable.",
        PanelBackground.Prism => "A clear lens that bends what’s behind it, with the music split into a spectrum along its lip.",
        _ => "Flat black, like the notch it grows out of.",
    };
}

public sealed class PomodoroSettings
{
    public bool Enabled { get; set; }
    public int FocusMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int SessionsPerCycle { get; set; } = 4;
    public bool SoundEnabled { get; set; } = true;
    public string Sound { get; set; } = "hero_decorative-celebration-01";
}

public sealed class SoundSettings
{
    public bool ClaudeAlertEnabled { get; set; }
    public string ClaudeAlert { get; set; } = "alert_simple";
    public bool ClaudeDoneEnabled { get; set; }
    public string ClaudeDone { get; set; } = "notification_simple-02";
}
