using System.Text.Encodings.Web;
using System.Text.Json;

namespace ClaudeContextMenu;

public sealed class ConfigStore(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string DefaultPath { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "claude-code-context-menu",
        "config.json");

    public string Path { get; } = path;

    public bool Exists => File.Exists(Path);

    public MenuConfig Load() =>
        JsonSerializer.Deserialize<MenuConfig>(File.ReadAllText(Path), Options) ?? new MenuConfig();

    public void Save(MenuConfig config)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var temp = Path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(config, Options));
        File.Move(temp, Path, overwrite: true);
    }
}
