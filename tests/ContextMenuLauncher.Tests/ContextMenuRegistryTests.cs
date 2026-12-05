using Microsoft.Win32;

namespace ContextMenuLauncher.Tests;

/// <summary>Writes to a throwaway key under HKCU\Software instead of Software\Classes.</summary>
public sealed class ContextMenuRegistryTests : IDisposable
{
    private readonly string classesPath = $@"Software\ContextMenuLauncherTests\{Guid.NewGuid():N}";
    private readonly ContextMenuRegistry registry;

    public ContextMenuRegistryTests() => registry = new ContextMenuRegistry(Registry.CurrentUser, classesPath);

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(classesPath, throwOnMissingSubKey: false);

    private static MenuConfig SampleConfig() => new()
    {
        RegistryKeyName = "ClaudeCode",
        MenuTitle = "Claude Code",
        Icon = @"%USERPROFILE%\.local\bin\claude.exe",
        ShowOnBackground = true,
        ShowOnDirectory = true,
        ShowOnDrive = false,
        Entries =
        [
            new() { Label = "claude", Executable = @"%LOCALAPPDATA%\wt.exe", Arguments = "-d \"{dir}\" pwsh.exe -Command claude" },
            new() { Label = "disabled", Executable = "cmd.exe", Enabled = false },
            new() { Label = "claude --continue", Executable = @"%LOCALAPPDATA%\wt.exe", Arguments = "-d \"{dir}\" pwsh.exe -Command claude --continue", Icon = "pwsh.exe" },
        ],
    };

    private RegistryKey? Open(string relative) => Registry.CurrentUser.OpenSubKey($@"{classesPath}\{relative}");

    [Fact]
    public void Apply_WritesCascadingMenuToSelectedLocations()
    {
        registry.Apply(SampleConfig());

        foreach (var location in new[] { @"Directory\Background\shell", @"Directory\shell" })
        {
            using var menu = Open($@"{location}\ClaudeCode");
            Assert.NotNull(menu);
            Assert.Equal("Claude Code", menu.GetValue("MUIVerb"));
            Assert.Equal("", menu.GetValue("SubCommands"));
            Assert.Equal(RegistryValueKind.ExpandString, menu.GetValueKind("Icon"));

            using var shell = menu.OpenSubKey("shell")!;
            Assert.Equal(["001", "002"], shell.GetSubKeyNames().Order());

            using var command = shell.OpenSubKey(@"001\command")!;
            Assert.Equal(RegistryValueKind.ExpandString, command.GetValueKind(""));
            Assert.Equal(
                "\"%LOCALAPPDATA%\\wt.exe\" -d \"%V\\.\" pwsh.exe -Command claude",
                command.GetValue("", null, RegistryValueOptions.DoNotExpandEnvironmentNames));
        }
        using var drive = Open(@"Drive\shell\ClaudeCode");
        Assert.Null(drive);
    }

    [Fact]
    public void Apply_RemovesEntriesThatNoLongerExist()
    {
        var config = SampleConfig();
        registry.Apply(config);

        config.Entries.RemoveAt(2);
        config.ShowOnDirectory = false;
        registry.Apply(config);

        using var shell = Open(@"Directory\Background\shell\ClaudeCode\shell")!;
        Assert.Equal(["001"], shell.GetSubKeyNames());
        using var directory = Open(@"Directory\shell\ClaudeCode");
        Assert.Null(directory);
    }

    [Fact]
    public void Apply_WithNoEnabledEntriesLeavesNoMenu()
    {
        var config = SampleConfig();
        config.Entries.ForEach(e => e.Enabled = false);

        registry.Apply(config);

        using var menu = Open(@"Directory\Background\shell\ClaudeCode");
        Assert.Null(menu);
    }

    [Fact]
    public void Remove_DeletesEveryLocation()
    {
        var config = SampleConfig();
        config.ShowOnDrive = true;
        registry.Apply(config);

        registry.Remove("ClaudeCode");

        foreach (var location in new[] { @"Directory\Background\shell", @"Directory\shell", @"Drive\shell" })
        {
            using var menu = Open($@"{location}\ClaudeCode");
            Assert.Null(menu);
        }
    }

    [Fact]
    public void Import_ReadsBackWhatApplyWrote()
    {
        var config = SampleConfig();
        registry.Apply(config);

        var imported = registry.Import("ClaudeCode");

        Assert.NotNull(imported);
        Assert.Equal(config.MenuTitle, imported.MenuTitle);
        Assert.Equal(config.Icon, imported.Icon);
        Assert.True(imported.ShowOnBackground);
        Assert.True(imported.ShowOnDirectory);
        Assert.False(imported.ShowOnDrive);
        var expected = config.Entries.Where(e => e.Enabled).ToList();
        Assert.Equal(expected.Count, imported.Entries.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i].Label, imported.Entries[i].Label);
            Assert.Equal(expected[i].Executable, imported.Entries[i].Executable);
            Assert.Equal(expected[i].Arguments, imported.Entries[i].Arguments);
            Assert.Equal(expected[i].Icon, imported.Entries[i].Icon);
        }
    }

    [Fact]
    public void Import_ReadsHandWrittenMenuInKeyNameOrder()
    {
        using (var menu = Registry.CurrentUser.CreateSubKey($@"{classesPath}\Directory\Background\shell\ClaudeCode"))
        {
            menu.SetValue("MUIVerb", "Claude Code");
            menu.SetValue("SubCommands", "");
            foreach (var (key, label, args) in new[] { ("20-continue", "claude --continue", "claude --continue"), ("10-claude", "claude", "claude") })
            {
                using var item = menu.CreateSubKey($@"shell\{key}");
                item.SetValue("MUIVerb", label);
                using var command = item.CreateSubKey("command");
                command.SetValue(
                    "",
                    $"\"%LOCALAPPDATA%\\Microsoft\\WindowsApps\\wt.exe\" -d \"%V\\.\" pwsh.exe -NoLogo -NoExit -Command {args}",
                    RegistryValueKind.ExpandString);
            }
        }

        var imported = registry.Import("ClaudeCode");

        Assert.NotNull(imported);
        Assert.True(imported.ShowOnBackground);
        Assert.False(imported.ShowOnDirectory);
        Assert.Equal(["claude", "claude --continue"], imported.Entries.Select(e => e.Label));
        Assert.Equal(@"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe", imported.Entries[0].Executable);
        Assert.Equal("-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude", imported.Entries[0].Arguments);
    }

    [Fact]
    public void Import_ReturnsNullWhenNothingIsRegistered()
    {
        Assert.Null(registry.Import("ClaudeCode"));
    }
}
