using System.Runtime.InteropServices;

namespace ContextMenuLauncher;

internal static partial class Program
{
    private const int AttachParentProcess = -1;

    [STAThread]
    private static int Main(string[] args)
    {
        var store = new ConfigStore(ConfigStore.DefaultPath);
        var registry = ContextMenuRegistry.CurrentUser();

        if (args.Length > 0)
        {
            AttachConsole(AttachParentProcess);
            return RunCommand(args[0], store, registry);
        }

        var (config, status) = LoadInitialConfig(store, registry);
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(store, registry, config, status));
        return 0;
    }

    private static (MenuConfig Config, string Status) LoadInitialConfig(ConfigStore store, ContextMenuRegistry registry)
    {
        if (store.Exists)
        {
            return (store.Load(), $"設定を読み込みました: {store.Path}");
        }
        foreach (var keyName in new[] { MenuConfig.DefaultKeyName, MenuConfig.LegacyKeyName })
        {
            if (registry.Import(keyName) is { } imported)
            {
                return (imported, $"登録済みのメニュー（{keyName}）を取り込みました。保存すると設定ファイルを作成します。");
            }
        }
        return (MenuConfig.CreateDefault(), "初期設定を表示しています。保存して反映するとExplorerに追加されます。");
    }

    private static int RunCommand(string command, ConfigStore store, ContextMenuRegistry registry)
    {
        switch (command)
        {
            case "--apply":
                if (!store.Exists)
                {
                    Console.Error.WriteLine($"設定ファイルがありません: {store.Path}");
                    return 1;
                }
                var config = store.Load();
                var errors = config.Validate();
                if (errors.Count > 0)
                {
                    errors.ToList().ForEach(Console.Error.WriteLine);
                    return 1;
                }
                registry.Apply(config);
                Console.WriteLine("Explorerに反映しました。");
                return 0;
            case "--remove":
                registry.Remove(store.Exists ? store.Load().RegistryKeyName : MenuConfig.DefaultKeyName);
                Console.WriteLine("Explorerから削除しました。");
                return 0;
            default:
                Console.Error.WriteLine("使い方: ContextMenuLauncher.exe [--apply | --remove]");
                return 2;
        }
    }

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(int processId);
}
