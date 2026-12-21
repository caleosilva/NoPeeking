using System.Text.Json;

namespace NoPeeking.Core;

public sealed class AppConfig
{
    public Shortcut Increase { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x26);
    public Shortcut Decrease { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x28);
    public Shortcut Toggle { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x48);
    public Shortcut OpenBar { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x4F);
    public Shortcut SelectCurrent { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x41);
    public Shortcut Quit { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x51);
    public Shortcut MinimizeBar { get; set; } = new(ShortcutModifiers.Ctrl | ShortcutModifiers.Alt, 0x4D);
    public int LastOpacity { get; set; } = 50;
    public bool ClickThroughWhenHidden { get; set; } = true;
    public bool AutoHideBar { get; set; } = true;
    public double? BarLeft { get; set; }
    public double? BarTop { get; set; }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NoPeeking", "config.json");

    public static AppConfig Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (File.Exists(path))
            {
                var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), Json);
                if (cfg != null)
                {
                    cfg.LastOpacity = OpacityMath.Clamp(cfg.LastOpacity);
                    return cfg;
                }
            }
        }
        catch { /* config corrompida: usa o padrão */ }
        return new AppConfig();
    }

    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
    }
}
