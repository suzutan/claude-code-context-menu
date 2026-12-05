using System.ComponentModel;
using System.Diagnostics;

namespace ContextMenuLauncher;

internal sealed class MainForm : Form
{
    private const string ExecutableFilter = "実行ファイル (*.exe;*.cmd;*.bat)|*.exe;*.cmd;*.bat|すべてのファイル (*.*)|*.*";
    private const string IconFilter = "アイコン (*.ico;*.exe;*.dll)|*.ico;*.exe;*.dll|すべてのファイル (*.*)|*.*";

    private readonly ConfigStore store;
    private readonly ContextMenuRegistry registry;
    private MenuConfig config;

    /// <summary>Key currently registered by this app, removed when the key name changes.</summary>
    private string appliedKeyName;
    private bool loading;
    private bool dirty;

    private readonly TextBox keyNameBox = NewTextBox();
    private readonly TextBox titleBox = NewTextBox();
    private readonly TextBox menuIconBox = NewTextBox();
    private readonly CheckBox backgroundCheck = NewCheckBox("フォルダの背景");
    private readonly CheckBox directoryCheck = NewCheckBox("フォルダ");
    private readonly CheckBox driveCheck = NewCheckBox("ドライブ");

    private readonly CheckedListBox entryList = new() { Dock = DockStyle.Fill, IntegralHeight = false, CheckOnClick = false };

    private readonly TableLayoutPanel editor = NewTable(3);
    private readonly TextBox labelBox = NewTextBox();
    private readonly TextBox exeBox = NewTextBox();
    private readonly TextBox argsBox = NewTextBox();
    private readonly TextBox entryIconBox = NewTextBox();
    private readonly ComboBox presetBox = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox previewBox = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        Multiline = true,
        Height = 60,
        ScrollBars = ScrollBars.Vertical,
    };

    private readonly ToolStripStatusLabel statusLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    public MainForm(ConfigStore store, ContextMenuRegistry registry, MenuConfig config, string initialStatus)
    {
        this.store = store;
        this.registry = registry;
        this.config = config;
        appliedKeyName = config.RegistryKeyName;

        Text = "Context Menu Launcher";
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(900, 600);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        var root = NewTable(1);
        root.Dock = DockStyle.Fill;
        root.Padding = new Padding(8);
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(BuildMenuGroup(), 0, 0);
        root.Controls.Add(BuildEntriesArea(), 0, 1);
        root.Controls.Add(BuildBottomButtons(), 0, 2);

        var status = new StatusStrip();
        status.Items.Add(statusLabel);

        Controls.Add(root);
        Controls.Add(status);

        presetBox.Items.AddRange([.. Preset.All]);
        WireEvents();
        LoadConfigIntoControls();
        SetStatus(initialStatus);
    }

    private Control BuildMenuGroup()
    {
        var table = NewTable(3);
        AddRow(table, "表示名", titleBox);
        AddRow(table, "アイコン", menuIconBox, BrowseButton(menuIconBox, IconFilter));

        var locations = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        locations.Controls.AddRange([backgroundCheck, directoryCheck, driveCheck]);
        AddRow(table, "表示する場所", locations);
        AddRow(table, "レジストリキー名", keyNameBox, NewButton("このキーから取り込む", ImportFromRegistry));

        return Group("親メニュー", table, autoSize: true);
    }

    private Control BuildEntriesArea()
    {
        var area = NewTable(2);
        area.Dock = DockStyle.Fill;
        area.ColumnStyles.Clear();
        area.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        area.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        area.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var listPanel = NewTable(1);
        listPanel.Dock = DockStyle.Fill;
        listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        listPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        listPanel.Controls.Add(entryList, 0, 0);
        var listButtons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        listButtons.Controls.AddRange(
        [
            NewButton("追加", AddEntry),
            NewButton("複製", DuplicateEntry),
            NewButton("削除", DeleteEntry),
            NewButton("↑", () => MoveEntry(-1)),
            NewButton("↓", () => MoveEntry(1)),
        ]);
        listPanel.Controls.Add(listButtons, 0, 1);
        area.Controls.Add(Group("項目（チェックした項目を表示）", listPanel), 0, 0);

        AddRow(editor, "表示名", labelBox);
        AddRow(editor, "実行ファイル", exeBox, BrowseButton(exeBox, ExecutableFilter));
        AddRow(editor, "引数", argsBox);
        AddRow(editor, "アイコン", entryIconBox, BrowseButton(entryIconBox, IconFilter));
        AddRow(editor, "プリセット", presetBox, NewButton("適用", ApplyPreset));
        AddRow(editor, "登録されるコマンド", previewBox);
        var help = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            ForeColor = SystemColors.GrayText,
            Text = "{dir}は右クリックしたフォルダのパスに置き換わります。\n"
                + "%LOCALAPPDATA%などの環境変数や、Explorerの%Vもそのまま使えます。\n"
                + "プリセットを適用すると、実行するコマンドを残したまま起動方法だけを切り替えます。",
        };
        AddRow(editor, "", help);
        AddRow(editor, "", NewButton("フォルダを選んでテスト実行...", TestRun));
        editor.Dock = DockStyle.Fill;
        area.Controls.Add(Group("選択中の項目", editor), 1, 0);

        return area;
    }

    private Control BuildBottomButtons()
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
        };
        var apply = NewButton("保存してExplorerに反映", ApplyToExplorer);
        AcceptButton = apply;
        panel.Controls.AddRange(
        [
            NewButton("閉じる", Close),
            apply,
            NewButton("Explorerから削除", RemoveFromExplorer),
            NewButton("設定フォルダを開く", OpenConfigFolder),
        ]);
        return panel;
    }

    private void WireEvents()
    {
        keyNameBox.TextChanged += (_, _) => Edit(() => config.RegistryKeyName = keyNameBox.Text.Trim());
        titleBox.TextChanged += (_, _) => Edit(() => config.MenuTitle = titleBox.Text);
        menuIconBox.TextChanged += (_, _) => Edit(() => config.Icon = menuIconBox.Text);
        backgroundCheck.CheckedChanged += (_, _) => Edit(() => config.ShowOnBackground = backgroundCheck.Checked);
        directoryCheck.CheckedChanged += (_, _) => Edit(() => config.ShowOnDirectory = directoryCheck.Checked);
        driveCheck.CheckedChanged += (_, _) => Edit(() => config.ShowOnDrive = driveCheck.Checked);

        entryList.SelectedIndexChanged += (_, _) =>
        {
            if (!loading)
            {
                LoadSelectedEntry();
            }
        };
        entryList.ItemCheck += (_, e) => Edit(() => config.Entries[e.Index].Enabled = e.NewValue == CheckState.Checked);

        labelBox.TextChanged += (_, _) => EditEntry(e => e.Label = labelBox.Text, refreshList: true);
        exeBox.TextChanged += (_, _) => EditEntry(e => e.Executable = exeBox.Text);
        argsBox.TextChanged += (_, _) => EditEntry(e => e.Arguments = argsBox.Text);
        entryIconBox.TextChanged += (_, _) => EditEntry(e => e.Icon = entryIconBox.Text);

        FormClosing += OnFormClosing;
    }

    private MenuEntry? SelectedEntry =>
        entryList.SelectedIndex >= 0 ? config.Entries[entryList.SelectedIndex] : null;

    private void Edit(Action change)
    {
        if (loading)
        {
            return;
        }
        change();
        dirty = true;
    }

    private void EditEntry(Action<MenuEntry> change, bool refreshList = false)
    {
        var entry = SelectedEntry;
        if (loading || entry is null)
        {
            return;
        }
        change(entry);
        dirty = true;
        if (refreshList)
        {
            WithLoading(() => RefreshListItem(entryList.SelectedIndex));
        }
        UpdatePreview(entry);
    }

    private void LoadConfigIntoControls(int selectIndex = 0)
    {
        WithLoading(() =>
        {
            keyNameBox.Text = config.RegistryKeyName;
            titleBox.Text = config.MenuTitle;
            menuIconBox.Text = config.Icon;
            backgroundCheck.Checked = config.ShowOnBackground;
            directoryCheck.Checked = config.ShowOnDirectory;
            driveCheck.Checked = config.ShowOnDrive;

            entryList.Items.Clear();
            foreach (var entry in config.Entries)
            {
                entryList.Items.Add(entry, entry.Enabled);
            }
            if (config.Entries.Count > 0)
            {
                entryList.SelectedIndex = Math.Clamp(selectIndex, 0, config.Entries.Count - 1);
            }
        });
        LoadSelectedEntry();
    }

    private void LoadSelectedEntry()
    {
        var entry = SelectedEntry;
        editor.Enabled = entry is not null;
        WithLoading(() =>
        {
            labelBox.Text = entry?.Label ?? "";
            exeBox.Text = entry?.Executable ?? "";
            argsBox.Text = entry?.Arguments ?? "";
            entryIconBox.Text = entry?.Icon ?? "";
            presetBox.SelectedIndex = -1;
        });
        UpdatePreview(entry);
    }

    private void RefreshListItem(int index)
    {
        // Reassigning the item makes the list redraw its text; the check state has to be restored.
        var entry = config.Entries[index];
        entryList.Items[index] = entry;
        entryList.SetItemChecked(index, entry.Enabled);
    }

    private void UpdatePreview(MenuEntry? entry) =>
        previewBox.Text = entry is null || string.IsNullOrWhiteSpace(entry.Executable) ? "" : CommandLine.Build(entry);

    private void AddEntry()
    {
        var preset = Preset.All[0];
        config.Entries.Add(new MenuEntry { Label = "新しい項目", Executable = preset.Executable, Arguments = preset.BuildArguments("") });
        dirty = true;
        LoadConfigIntoControls(config.Entries.Count - 1);
        labelBox.Focus();
        labelBox.SelectAll();
    }

    private void DuplicateEntry()
    {
        if (SelectedEntry is not { } entry)
        {
            return;
        }
        var index = entryList.SelectedIndex + 1;
        config.Entries.Insert(index, entry.Clone());
        dirty = true;
        LoadConfigIntoControls(index);
    }

    private void DeleteEntry()
    {
        var index = entryList.SelectedIndex;
        if (index < 0)
        {
            return;
        }
        config.Entries.RemoveAt(index);
        dirty = true;
        LoadConfigIntoControls(index);
    }

    private void MoveEntry(int offset)
    {
        var index = entryList.SelectedIndex;
        var target = index + offset;
        if (index < 0 || target < 0 || target >= config.Entries.Count)
        {
            return;
        }
        (config.Entries[index], config.Entries[target]) = (config.Entries[target], config.Entries[index]);
        dirty = true;
        LoadConfigIntoControls(target);
    }

    private void ApplyPreset()
    {
        if (presetBox.SelectedItem is not Preset preset || SelectedEntry is not { } entry)
        {
            return;
        }
        var updated = entry.Clone();
        preset.ApplyTo(updated);
        // Setting the text boxes routes the change through EditEntry.
        exeBox.Text = updated.Executable;
        argsBox.Text = updated.Arguments;
    }

    private void ImportFromRegistry()
    {
        var keyName = keyNameBox.Text.Trim();
        if (keyName.Length == 0 || keyName.Contains('\\'))
        {
            ShowError("レジストリキー名が不正です。");
            return;
        }
        if (registry.Import(keyName) is not { } imported)
        {
            ShowError($"「{keyName}」のメニューは登録されていません。");
            return;
        }
        var answer = MessageBox.Show(
            this,
            $"「{keyName}」に登録済みのメニュー（{imported.Entries.Count}項目）で、編集中の内容を置き換えます。",
            Text,
            MessageBoxButtons.OKCancel,
            MessageBoxIcon.Question);
        if (answer != DialogResult.OK)
        {
            return;
        }
        config = imported;
        dirty = true;
        LoadConfigIntoControls();
        SetStatus($"「{keyName}」から取り込みました。保存すると設定ファイルに書き込みます。");
    }

    private void TestRun()
    {
        if (SelectedEntry is not { } entry || string.IsNullOrWhiteSpace(entry.Executable))
        {
            return;
        }
        using var dialog = new FolderBrowserDialog
        {
            Description = "テスト実行するフォルダを選んでください",
            UseDescriptionForTitle = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        var (fileName, arguments) = CommandLine.Resolve(entry, dialog.SelectedPath);
        try
        {
            Process.Start(new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = true,
                WorkingDirectory = dialog.SelectedPath,
            });
            SetStatus($"テスト実行しました: {fileName} {arguments}");
        }
        catch (Win32Exception ex)
        {
            ShowError($"起動できませんでした。\n\n{fileName} {arguments}\n\n{ex.Message}");
        }
    }

    private void ApplyToExplorer()
    {
        var errors = config.Validate();
        if (errors.Count > 0)
        {
            ShowError(string.Join("\n", errors));
            return;
        }
        var keyChanged = !string.Equals(appliedKeyName, config.RegistryKeyName, StringComparison.OrdinalIgnoreCase);
        if (keyChanged && registry.Import(config.RegistryKeyName) is not null)
        {
            var answer = MessageBox.Show(
                this,
                $"レジストリキー「{config.RegistryKeyName}」は既に登録されています。上書きしますか？",
                Text,
                MessageBoxButtons.OKCancel,
                MessageBoxIcon.Warning);
            if (answer != DialogResult.OK)
            {
                return;
            }
        }
        try
        {
            store.Save(config);
            if (keyChanged)
            {
                registry.Remove(appliedKeyName);
            }
            registry.Apply(config);
            appliedKeyName = config.RegistryKeyName;
            dirty = false;
            var count = config.Entries.Count(e => e.Enabled);
            SetStatus(count == 0
                ? "保存しました。有効な項目が無いため、メニューは表示されません。"
                : $"保存してExplorerに反映しました（{count}項目）。");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"反映に失敗しました。\n\n{ex.Message}");
        }
    }

    private void RemoveFromExplorer()
    {
        var answer = MessageBox.Show(
            this,
            $"Explorerの右クリックメニューから「{config.MenuTitle}」を削除します。\n設定ファイルは残るため、あとで再度反映できます。",
            Text,
            MessageBoxButtons.OKCancel,
            MessageBoxIcon.Question);
        if (answer != DialogResult.OK)
        {
            return;
        }
        registry.Remove(appliedKeyName);
        registry.Remove(config.RegistryKeyName);
        SetStatus("Explorerから削除しました。");
    }

    private void OpenConfigFolder()
    {
        var folder = Path.GetDirectoryName(store.Path)!;
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!dirty)
        {
            return;
        }
        var answer = MessageBox.Show(
            this,
            "変更が保存されていません。保存してExplorerに反映しますか？",
            Text,
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Warning);
        if (answer == DialogResult.Cancel)
        {
            e.Cancel = true;
        }
        else if (answer == DialogResult.Yes)
        {
            ApplyToExplorer();
            e.Cancel = dirty;
        }
    }

    private void WithLoading(Action action)
    {
        var previous = loading;
        loading = true;
        try
        {
            action();
        }
        finally
        {
            loading = previous;
        }
    }

    private void SetStatus(string message) => statusLabel.Text = message;

    private void ShowError(string message) =>
        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);

    private Button BrowseButton(TextBox target, string filter) => NewButton("参照...", () =>
    {
        using var dialog = new OpenFileDialog { Filter = filter };
        var current = Environment.ExpandEnvironmentVariables(target.Text.Trim('"'));
        if (File.Exists(current))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(current);
        }
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            target.Text = dialog.FileName;
        }
    });

    private static void AddRow(TableLayoutPanel table, string label, Control control, Control? trailing = null)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 3) }, 0, row);
        table.Controls.Add(control, 1, row);
        if (trailing is null)
        {
            table.SetColumnSpan(control, 2);
        }
        else
        {
            table.Controls.Add(trailing, 2, row);
        }
    }

    private static GroupBox Group(string text, Control content, bool autoSize = false)
    {
        content.Dock = DockStyle.Fill;
        var group = new GroupBox { Text = text, Dock = DockStyle.Fill, Padding = new Padding(8) };
        if (autoSize)
        {
            group.AutoSize = true;
            group.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        }
        group.Controls.Add(content);
        return group;
    }

    private static TableLayoutPanel NewTable(int columns)
    {
        var table = new TableLayoutPanel { ColumnCount = columns, AutoSize = true, Dock = DockStyle.Top };
        if (columns == 3)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }
        return table;
    }

    private static TextBox NewTextBox() => new() { Dock = DockStyle.Fill };

    private static CheckBox NewCheckBox(string text) => new() { Text = text, AutoSize = true };

    private static Button NewButton(string text, Action onClick)
    {
        var button = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(6, 2, 6, 2) };
        button.Click += (_, _) => onClick();
        return button;
    }
}
