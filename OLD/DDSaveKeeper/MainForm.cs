using System.Diagnostics;

namespace DDSaveKeeper;

public sealed class MainForm : Form
{
    private readonly SnapshotStore _store;
    private readonly ComboBox _profiles = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ListBox _snapshots = new() { Dock = DockStyle.Fill };
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DDSaveKeeper");

    public MainForm()
    {
        Text = "DD Save Keeper";
        ClientSize = new Size(640, 400);
        _store = new SnapshotStore(_root);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        AddButton(buttons, "Сохранить", SaveSnapshot);
        AddButton(buttons, "Восстановить", RestoreSnapshot);
        AddButton(buttons, "Указать профиль...", Browse);

        _snapshots.Format += (_, e) => e.Value = Path.GetFileName((string)e.ListItem!);
        _profiles.SelectedIndexChanged += (_, _) => Reload();

        Controls.Add(_snapshots);
        Controls.Add(_profiles);
        Controls.Add(buttons);

        _profiles.Items.AddRange(SaveLocator.FindProfiles().ToArray<object>());
        if (_profiles.Items.Count > 0) _profiles.SelectedIndex = 0;
    }

    private static void AddButton(Control parent, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        };
        parent.Controls.Add(button);
    }

    private string Profile => _profiles.SelectedItem as string
        ?? throw new InvalidOperationException("Сначала выберите профиль.");

    private void Reload()
    {
        _snapshots.Items.Clear();
        _snapshots.Items.AddRange(_store.List(Profile).ToArray<object>());
    }

    private static void EnsureGameClosed()
    {
        if (Process.GetProcessesByName("Darkest").Length > 0)
            throw new InvalidOperationException("Сначала полностью закройте игру.");
    }

    private void SaveSnapshot()
    {
        EnsureGameClosed();
        _store.Save(Profile);
        Reload();
    }

    private void RestoreSnapshot()
    {
        EnsureGameClosed();
        var snapshot = _snapshots.SelectedItem as string
            ?? throw new InvalidOperationException("Выберите снимок в списке.");
        if (MessageBox.Show($"Заменить текущее сохранение снимком {Path.GetFileName(snapshot)}?",
                "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        _store.Restore(snapshot, Profile);
        Reload();
    }

    private void Browse()
    {
        using var dialog = new FolderBrowserDialog { Description = "Папка profile_N" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        if (!SaveLocator.IsProfileDir(dialog.SelectedPath))
            throw new InvalidOperationException("Нужна папка с именем вида profile_0.");
        if (!_profiles.Items.Contains(dialog.SelectedPath)) _profiles.Items.Add(dialog.SelectedPath);
        _profiles.SelectedItem = dialog.SelectedPath;
    }
}
