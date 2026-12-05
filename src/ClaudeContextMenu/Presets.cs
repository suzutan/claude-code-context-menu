namespace ClaudeContextMenu;

public sealed record Preset(string Name, string Executable, string Arguments)
{
    private const string WindowsTerminal = @"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe";

    public static IReadOnlyList<Preset> All { get; } =
    [
        new("Windows Terminal + PowerShell 7", WindowsTerminal, "-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude"),
        new("Windows Terminal + Windows PowerShell", WindowsTerminal, "-d \"{dir}\" powershell.exe -NoLogo -NoExit -Command claude"),
        new("Windows Terminal + コマンドプロンプト", WindowsTerminal, "-d \"{dir}\" cmd.exe /k claude"),
        new("PowerShell 7（単独ウィンドウ）", "pwsh.exe", "-NoLogo -NoExit -WorkingDirectory \"{dir}\" -Command claude"),
        new("コマンドプロンプト（単独ウィンドウ）", "cmd.exe", "/k cd /d \"{dir}\" && claude"),
    ];

    public override string ToString() => Name;
}
