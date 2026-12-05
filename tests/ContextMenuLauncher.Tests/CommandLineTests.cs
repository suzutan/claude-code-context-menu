namespace ContextMenuLauncher.Tests;

public class CommandLineTests
{
    [Fact]
    public void Build_QuotesExecutableAndExpandsDirPlaceholder()
    {
        var entry = new MenuEntry
        {
            Executable = @"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe",
            Arguments = "-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude",
        };

        Assert.Equal(
            "\"%LOCALAPPDATA%\\Microsoft\\WindowsApps\\wt.exe\" -d \"%V\\.\" pwsh.exe -NoLogo -NoExit -Command claude",
            CommandLine.Build(entry));
    }

    [Fact]
    public void Build_KeepsAlreadyQuotedExecutable()
    {
        var entry = new MenuEntry { Executable = "\"C:\\Program Files\\Tool\\tool.exe\"", Arguments = "" };

        Assert.Equal("\"C:\\Program Files\\Tool\\tool.exe\"", CommandLine.Build(entry));
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\a.exe\" -x y", "C:\\Program Files\\a.exe", "-x y")]
    [InlineData("cmd.exe /k claude", "cmd.exe", "/k claude")]
    [InlineData("notepad.exe", "notepad.exe", "")]
    [InlineData("\"C:\\a.exe\"", "C:\\a.exe", "")]
    public void Split_SeparatesExecutableFromArguments(string command, string exe, string args)
    {
        Assert.Equal((exe, args), CommandLine.Split(command));
    }

    [Fact]
    public void SplitAndToPlaceholder_RoundTripThroughBuild()
    {
        const string registered =
            "\"%LOCALAPPDATA%\\Microsoft\\WindowsApps\\wt.exe\" -d \"%V\\.\" pwsh.exe -NoLogo -NoExit -Command claude --continue";

        var (exe, args) = CommandLine.Split(registered);
        var entry = new MenuEntry { Executable = exe, Arguments = CommandLine.ToPlaceholder(args) };

        Assert.Equal("-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude --continue", entry.Arguments);
        Assert.Equal(registered, CommandLine.Build(entry));
    }

    [Theory]
    [InlineData(@"C:\Users\me\My Project", "-d \"C:\\Users\\me\\My Project\\.\" pwsh.exe")]
    [InlineData(@"C:\", "-d \"C:\\\\.\" pwsh.exe")]
    public void Resolve_SubstitutesDirectoryAndEnvironment(string directory, string expectedArgs)
    {
        var entry = new MenuEntry { Executable = @"%SystemRoot%\wt.exe", Arguments = "-d \"{dir}\" pwsh.exe" };

        var (fileName, arguments) = CommandLine.Resolve(entry, directory);

        Assert.Equal(Path.Combine(Environment.GetEnvironmentVariable("SystemRoot")!, "wt.exe"), fileName);
        Assert.Equal(expectedArgs, arguments);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_PassesDirectoryToRealProcess(bool driveRoot)
    {
        var temp = Path.Combine(Path.GetTempPath(), $"ContextMenuLauncher Tests {Guid.NewGuid():N}");
        Directory.CreateDirectory(temp);
        try
        {
            var directory = driveRoot ? Path.GetPathRoot(temp)! : temp;
            var output = Path.Combine(temp, "cwd.txt");
            var entry = new MenuEntry { Executable = "%ComSpec%", Arguments = $"/c cd /d \"{{dir}}\" && cd > \"{output}\"" };

            var (fileName, arguments) = CommandLine.Resolve(entry, directory);
            using (var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(fileName, arguments) { CreateNoWindow = true }))
            {
                process!.WaitForExit();
            }

            Assert.Equal(directory, File.ReadAllText(output).Trim(), ignoreCase: true);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }
}
