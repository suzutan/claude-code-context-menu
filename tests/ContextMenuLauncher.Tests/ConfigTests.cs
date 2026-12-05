namespace ContextMenuLauncher.Tests;

public sealed class ConfigTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), $"ContextMenuLauncherTests-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Store_RoundTripsConfig()
    {
        var store = new ConfigStore(Path.Combine(directory, "nested", "config.json"));
        var config = MenuConfig.CreateDefault();
        config.ShowOnDrive = true;
        config.Entries[1].Enabled = false;

        store.Save(config);
        var loaded = store.Load();

        Assert.True(store.Exists);
        Assert.True(loaded.ShowOnDrive);
        Assert.Equal(config.Entries.Select(e => (e.Label, e.Executable, e.Arguments, e.Enabled)),
            loaded.Entries.Select(e => (e.Label, e.Executable, e.Arguments, e.Enabled)));
        Assert.Contains("\"{dir}\"", File.ReadAllText(store.Path).Replace("\\\"", "\""));
    }

    [Fact]
    public void Validate_AcceptsDefaultConfig()
    {
        Assert.Empty(MenuConfig.CreateDefault().Validate());
    }

    [Fact]
    public void Validate_ReportsMissingFieldsOnlyForEnabledEntries()
    {
        var config = new MenuConfig
        {
            Entries =
            [
                new() { Label = "", Executable = "" },
                new() { Label = "", Executable = "", Enabled = false },
            ],
        };

        Assert.Equal(2, config.Validate().Count);
    }

    [Fact]
    public void Validate_RequiresAtLeastOneLocation()
    {
        var config = MenuConfig.CreateDefault();
        config.ShowOnBackground = false;
        config.ShowOnDirectory = false;

        Assert.Single(config.Validate());
    }
}
