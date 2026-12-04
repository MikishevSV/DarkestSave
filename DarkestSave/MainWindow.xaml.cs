using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
/*
using System.Text;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
*/

namespace DarkestSave
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            BrowseGameButton.Click += (_, _) =>
                SelectFolder(GameBox, "Папка сохранений игры (profile_N)");

            BrowseStoreButton.Click += (_, _) =>
                SelectFolder(StoreBox, "Папка для хранения копий");

            LoadSettings();
            Closing += OnClosing;

            SaveButton.Click += (_, _) => SaveGame();
            LoadButton.Click += (_, _) => LoadGame(chooseFolder: false);
            LoadFromButton.Click += (_, _) => LoadGame(chooseFolder: true);
        }

        private void SelectFolder(TextBox target, string title)
        {
            var dialog = new OpenFolderDialog { Title = title };

            if (Directory.Exists(target.Text))
                dialog.InitialDirectory = Path.GetFullPath(target.Text);

            if (dialog.ShowDialog(this) == true)
                target.Text = dialog.FolderName;
        }
        private void LoadSettings()
        {
            try
            {
                var settings = AppSettings.Load();
                GameBox.Text = settings.GameSavePath;
                StoreBox.Text = settings.BackupPath;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось прочитать настройки:\n{ex.Message}", "Ошибка");
            }
        }

        private void OnClosing(object? sender, CancelEventArgs e)
        {
            try
            {
                new AppSettings
                {
                    GameSavePath = GameBox.Text.Trim(),
                    BackupPath = StoreBox.Text.Trim()
                }.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить настройки:\n{ex.Message}", "Ошибка");
            }
        }

        private void SaveGame()
        {
            try
            {
                SaveManager.Save(GameBox.Text, StoreBox.Text);
                MessageBox.Show("Сохранение выполнено.", "Darkest Save");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void LoadGame(bool chooseFolder)
        {
            try
            {
                string source;
                if (chooseFolder)
                {
                    var dialog = new OpenFolderDialog { Title = "Какую копию загрузить?" };
                    if (Directory.Exists(StoreBox.Text))
                        dialog.InitialDirectory = Path.GetFullPath(StoreBox.Text);
                    if (dialog.ShowDialog(this) != true) return;
                    source = dialog.FolderName;
                }
                else
                {
                    source = SaveManager.LastSavePath(StoreBox.Text);
                }

                var answer = MessageBox.Show(
                    $"Заменить текущее состояние игры копией «{Path.GetFileName(source)}»?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes) return;

                SaveManager.Load(source, GameBox.Text, StoreBox.Text);
                MessageBox.Show("Загрузка выполнена.", "Darkest Save");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }
    }
}