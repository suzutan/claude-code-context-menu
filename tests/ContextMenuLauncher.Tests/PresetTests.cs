namespace ContextMenuLauncher.Tests;

public class PresetTests
{
    private static Preset Named(string prefix) => Preset.All.Single(p => p.Name.StartsWith(prefix, StringComparison.Ordinal));

    [Fact]
    public void BuildArguments_AppendsCommandAfterSwitch()
    {
        var pwsh = Named("Windows Terminal + PowerShell 7");

        Assert.Equal("-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude --continue", pwsh.BuildArguments("claude --continue"));
        Assert.Equal("-d \"{dir}\" pwsh.exe -NoLogo -NoExit", pwsh.BuildArguments(""));
    }

    [Fact]
    public void BuildArguments_WithoutSwitchAppendsCommandDirectly()
    {
        Assert.Equal("-d \"{dir}\" codex", Named("Windows Terminal（").BuildArguments("codex"));
    }

    [Fact]
    public void ApplyTo_KeepsCommandWhenSwitchingPresets()
    {
        var entry = new MenuEntry();
        Named("Windows Terminal + PowerShell 7").ApplyTo(entry);
        entry.Arguments += " -Command claude --continue";

        Named("コマンドプロンプト（").ApplyTo(entry);
        Assert.Equal("cmd.exe", entry.Executable);
        Assert.Equal("/k cd /d \"{dir}\" && claude --continue", entry.Arguments);

        Named("Windows Terminal（").ApplyTo(entry);
        Assert.Equal("-d \"{dir}\" claude --continue", entry.Arguments);

        Named("Windows Terminal + コマンドプロンプト").ApplyTo(entry);
        Assert.Equal("-d \"{dir}\" cmd.exe /k claude --continue", entry.Arguments);
    }

    [Fact]
    public void FindCommand_PrefersTheMostSpecificPreset()
    {
        var entry = new MenuEntry
        {
            Executable = @"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe",
            Arguments = "-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude",
        };

        Assert.Equal("claude", Preset.FindCommand(entry));
    }

    [Fact]
    public void FindCommand_ReturnsEmptyForCustomEntries()
    {
        var entry = new MenuEntry { Executable = @"C:\tools\custom.exe", Arguments = "--here \"{dir}\"" };

        Assert.Equal("", Preset.FindCommand(entry));
    }
}
