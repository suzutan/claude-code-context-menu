using Microsoft.Win32;

namespace ContextMenuLauncher;

/// <summary>Writes the cascading menu as classic shell verbs under HKCU\Software\Classes.</summary>
public sealed class ContextMenuRegistry(RegistryKey root, string classesPath)
{
    internal const string BackgroundLocation = @"Directory\Background\shell";
    internal const string DirectoryLocation = @"Directory\shell";
    internal const string DriveLocation = @"Drive\shell";

    private static readonly string[] AllLocations = [BackgroundLocation, DirectoryLocation, DriveLocation];

    public static ContextMenuRegistry CurrentUser() => new(Registry.CurrentUser, @"Software\Classes");

    /// <summary>Replaces the menu in the registry with <paramref name="config"/>.</summary>
    public void Apply(MenuConfig config)
    {
        Remove(config.RegistryKeyName);
        var entries = config.Entries.Where(e => e.Enabled).ToList();
        if (entries.Count == 0)
        {
            return;
        }

        foreach (var location in SelectedLocations(config))
        {
            using var menu = root.CreateSubKey(MenuPath(location, config.RegistryKeyName));
            menu.SetValue("MUIVerb", config.MenuTitle);
            menu.SetValue("SubCommands", "");
            SetIcon(menu, config.Icon);

            for (var i = 0; i < entries.Count; i++)
            {
                // Explorer orders subcommands by key name.
                using var item = menu.CreateSubKey($@"shell\{i + 1:D3}");
                item.SetValue("MUIVerb", entries[i].Label);
                SetIcon(item, entries[i].Icon);
                using var command = item.CreateSubKey("command");
                command.SetValue("", CommandLine.Build(entries[i]), RegistryValueKind.ExpandString);
            }
        }
    }

    /// <summary>Removes the menu from every location.</summary>
    public void Remove(string keyName)
    {
        foreach (var location in AllLocations)
        {
            root.DeleteSubKeyTree(MenuPath(location, keyName), throwOnMissingSubKey: false);
        }
    }

    /// <summary>Reads an existing menu back into a config, or null when none is registered.</summary>
    public MenuConfig? Import(string keyName)
    {
        var present = AllLocations.Where(l => Exists(l, keyName)).ToHashSet();
        var source = AllLocations.FirstOrDefault(present.Contains);
        if (source is null)
        {
            return null;
        }

        using var menu = root.OpenSubKey(MenuPath(source, keyName))!;
        var config = new MenuConfig
        {
            RegistryKeyName = keyName,
            MenuTitle = ReadString(menu, "MUIVerb") ?? keyName,
            Icon = ReadString(menu, "Icon") ?? "",
            ShowOnBackground = present.Contains(BackgroundLocation),
            ShowOnDirectory = present.Contains(DirectoryLocation),
            ShowOnDrive = present.Contains(DriveLocation),
        };

        using var shell = menu.OpenSubKey("shell");
        foreach (var name in shell?.GetSubKeyNames().Order(StringComparer.OrdinalIgnoreCase) ?? Enumerable.Empty<string>())
        {
            using var item = shell!.OpenSubKey(name)!;
            using var commandKey = item.OpenSubKey("command");
            var command = commandKey is null ? null : ReadString(commandKey, "");
            if (command is null)
            {
                continue;
            }
            var (exe, args) = CommandLine.Split(command);
            config.Entries.Add(new MenuEntry
            {
                Label = ReadString(item, "MUIVerb") ?? ReadString(item, "") ?? name,
                Executable = exe,
                Arguments = CommandLine.ToPlaceholder(args),
                Icon = ReadString(item, "Icon") ?? "",
            });
        }
        return config;
    }

    private IEnumerable<string> SelectedLocations(MenuConfig config)
    {
        if (config.ShowOnBackground)
        {
            yield return BackgroundLocation;
        }
        if (config.ShowOnDirectory)
        {
            yield return DirectoryLocation;
        }
        if (config.ShowOnDrive)
        {
            yield return DriveLocation;
        }
    }

    private bool Exists(string location, string keyName)
    {
        using var key = root.OpenSubKey(MenuPath(location, keyName));
        return key is not null;
    }

    private string MenuPath(string location, string keyName) => $@"{classesPath}\{location}\{keyName}";

    private static void SetIcon(RegistryKey key, string icon)
    {
        if (!string.IsNullOrWhiteSpace(icon))
        {
            key.SetValue("Icon", icon.Trim(), RegistryValueKind.ExpandString);
        }
    }

    private static string? ReadString(RegistryKey key, string name) =>
        key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
}
