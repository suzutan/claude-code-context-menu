namespace ContextMenuLauncher;

/// <summary>
/// A way to open a shell in the target folder. The command to run is appended after
/// <see cref="CommandSwitch"/>, so switching presets keeps the command.
/// </summary>
public sealed record Preset(string Name, string Executable, string ShellArguments, string CommandSwitch)
{
    private const string WindowsTerminal = @"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe";

    public static IReadOnlyList<Preset> All { get; } =
    [
        new("Windows Terminal + PowerShell 7", WindowsTerminal, "-d \"{dir}\" pwsh.exe -NoLogo -NoExit", "-Command"),
        new("Windows Terminal + Windows PowerShell", WindowsTerminal, "-d \"{dir}\" powershell.exe -NoLogo -NoExit", "-Command"),
        new("Windows Terminal + コマンドプロンプト", WindowsTerminal, "-d \"{dir}\" cmd.exe", "/k"),
        new("Windows Terminal（既定のプロファイル）", WindowsTerminal, "-d \"{dir}\"", ""),
        new("PowerShell 7（単独ウィンドウ）", "pwsh.exe", "-NoLogo -NoExit -WorkingDirectory \"{dir}\"", "-Command"),
        new("コマンドプロンプト（単独ウィンドウ）", "cmd.exe", "/k cd /d \"{dir}\"", "&&"),
    ];

    public string BuildArguments(string command)
    {
        command = command.Trim();
        return command.Length == 0
            ? ShellArguments
            : string.Join(' ', new[] { ShellArguments, CommandSwitch, command }.Where(s => s.Length > 0));
    }

    /// <summary>Sets the entry to this preset, keeping the command of whichever preset it was made from.</summary>
    public void ApplyTo(MenuEntry entry)
    {
        var command = FindCommand(entry);
        entry.Executable = Executable;
        entry.Arguments = BuildArguments(command);
    }

    /// <summary>The command part of an entry made from a preset, or empty when no preset matches.</summary>
    public static string FindCommand(MenuEntry entry) =>
        All.OrderByDescending(p => p.ShellArguments.Length + p.CommandSwitch.Length)
            .Select(p => p.ExtractCommand(entry))
            .FirstOrDefault(c => c is not null) ?? "";

    private string? ExtractCommand(MenuEntry entry)
    {
        if (!string.Equals(entry.Executable.Trim(), Executable, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        var args = entry.Arguments.Trim();
        if (args == ShellArguments)
        {
            return "";
        }
        var prefix = CommandSwitch.Length == 0 ? $"{ShellArguments} " : $"{ShellArguments} {CommandSwitch} ";
        return args.StartsWith(prefix, StringComparison.Ordinal) ? args[prefix.Length..].Trim() : null;
    }

    public override string ToString() => Name;
}
