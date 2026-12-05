namespace ContextMenuLauncher;

public static class CommandLine
{
    public const string DirPlaceholder = "{dir}";

    /// <summary>
    /// What <see cref="DirPlaceholder"/> becomes in the registry. Explorer replaces %V with the folder path.
    /// The trailing "\." keeps a quoted drive root ("C:\") from escaping its closing quote.
    /// </summary>
    public const string ExplorerDirToken = @"%V\.";

    /// <summary>Builds the registry command string for an entry.</summary>
    public static string Build(MenuEntry entry)
    {
        var exe = entry.Executable.Trim();
        var quotedExe = exe.StartsWith('"') ? exe : $"\"{exe}\"";
        var args = entry.Arguments.Trim().Replace(DirPlaceholder, ExplorerDirToken, StringComparison.OrdinalIgnoreCase);
        return args.Length == 0 ? quotedExe : $"{quotedExe} {args}";
    }

    /// <summary>Splits a command string into the executable (unquoted) and the rest.</summary>
    public static (string Executable, string Arguments) Split(string command)
    {
        command = command.Trim();
        if (command.StartsWith('"'))
        {
            var end = command.IndexOf('"', 1);
            return end < 0
                ? (command.Trim('"'), "")
                : (command[1..end], command[(end + 1)..].Trim());
        }
        var space = command.IndexOf(' ');
        return space < 0 ? (command, "") : (command[..space], command[(space + 1)..].Trim());
    }

    /// <summary>Turns Explorer's directory token back into <see cref="DirPlaceholder"/> for display.</summary>
    public static string ToPlaceholder(string arguments) =>
        arguments.Replace(ExplorerDirToken, DirPlaceholder, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Resolves the command Explorer would run for <paramref name="directory"/>:
    /// environment variables are expanded first, then %V is replaced.
    /// </summary>
    public static (string FileName, string Arguments) Resolve(MenuEntry entry, string directory)
    {
        var expanded = Environment.ExpandEnvironmentVariables(Build(entry));
        var (exe, args) = Split(expanded);
        return (exe, args.Replace("%V", directory, StringComparison.OrdinalIgnoreCase));
    }
}
