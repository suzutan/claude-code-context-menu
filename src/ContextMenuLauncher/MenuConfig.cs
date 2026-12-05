namespace ContextMenuLauncher;

/// <summary>Settings for the cascading menu and its entries. Persisted as JSON.</summary>
public sealed class MenuConfig
{
    public const string DefaultKeyName = "ContextMenuLauncher";

    /// <summary>Key name used by v0.1.0, which only launched Claude Code.</summary>
    public const string LegacyKeyName = "ClaudeCode";

    /// <summary>Name of the registry key that holds the cascading menu under each shell location.</summary>
    public string RegistryKeyName { get; set; } = DefaultKeyName;

    public string MenuTitle { get; set; } = "ここで実行";

    public string Icon { get; set; } = "";

    /// <summary>Right-click on empty space inside a folder.</summary>
    public bool ShowOnBackground { get; set; } = true;

    /// <summary>Right-click on a folder.</summary>
    public bool ShowOnDirectory { get; set; } = true;

    /// <summary>Right-click on a drive.</summary>
    public bool ShowOnDrive { get; set; }

    public List<MenuEntry> Entries { get; set; } = [];

    public static MenuConfig CreateDefault()
    {
        var shell = Preset.All[1];
        return new MenuConfig
        {
            Entries =
            [
                new() { Label = "Claude Code", Executable = shell.Executable, Arguments = shell.BuildArguments("claude") },
                new() { Label = "Claude Code（続きから）", Executable = shell.Executable, Arguments = shell.BuildArguments("claude --continue") },
                new() { Label = "PowerShell", Executable = shell.Executable, Arguments = shell.BuildArguments("") },
            ],
        };
    }

    /// <summary>Returns human-readable problems that prevent applying this config.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(RegistryKeyName) || RegistryKeyName.Contains('\\'))
        {
            errors.Add("レジストリキー名が不正です。");
        }
        if (string.IsNullOrWhiteSpace(MenuTitle))
        {
            errors.Add("親メニューの表示名が空です。");
        }
        if (!ShowOnBackground && !ShowOnDirectory && !ShowOnDrive)
        {
            errors.Add("表示する場所が1つも選ばれていません。");
        }
        for (var i = 0; i < Entries.Count; i++)
        {
            var e = Entries[i];
            if (!e.Enabled)
            {
                continue;
            }
            if (string.IsNullOrWhiteSpace(e.Label))
            {
                errors.Add($"{i + 1}番目の項目の表示名が空です。");
            }
            if (string.IsNullOrWhiteSpace(e.Executable))
            {
                errors.Add($"{i + 1}番目の項目（{e.Label}）の実行ファイルが空です。");
            }
        }
        return errors;
    }
}

public sealed class MenuEntry
{
    public bool Enabled { get; set; } = true;

    public string Label { get; set; } = "";

    public string Executable { get; set; } = "";

    /// <summary>Command-line arguments. <c>{dir}</c> is replaced with the target folder.</summary>
    public string Arguments { get; set; } = "";

    public string Icon { get; set; } = "";

    public MenuEntry Clone() => (MenuEntry)MemberwiseClone();

    public override string ToString() => string.IsNullOrWhiteSpace(Label) ? "(無題)" : Label;
}
