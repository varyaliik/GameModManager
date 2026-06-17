using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GameModManager.Models;
using GameModManager.Patterns.Facade;
using GameModManager.Patterns.Strategy;
using Microsoft.Win32;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace GameModManager
{
    public partial class MainWindow : Window
    {
        private readonly ModManagerFacade _facade;
        private List<Mod> _currentMods = new();
        private List<Profile> _currentProfiles = new();
        private Profile _selectedProfile;
        private Profile _loadedProfile;

        public MainWindow()
        {
            InitializeComponent();

            var basePath = AppDomain.CurrentDomain.BaseDirectory;
            var gameModsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft", "mods");
            var libraryPath = Path.Combine(basePath, "ModLibrary");
            var connectionString = $"Data Source={Path.Combine(basePath, "modmanager.db")};Version=3;";

            cmbFilterTag.ItemsSource = new List<string>
            {
                "Оружие", "Мобы", "Броня", "Инструменты", "Декор",
                "Еда", "Машины", "Магия", "Реалистичность", "RPG",
                "Индустриальные", "Блоки", "Руды", "Миры", "Интерфейс",
                "Постройки", "Хардкорные", "Оптимизация", "Хоррор"
            };

            _facade = new ModManagerFacade(gameModsPath, libraryPath, connectionString);

            _facade.AutoImportFromMinecraftModsFolder();
            LoadMods();
            LoadProfiles();
            UpdateStatusBar();
        }

        private void LoadMods()
        {
            _currentMods = _facade.GetAllMods() ?? new List<Mod>();

            if (_loadedProfile == null)
            {
                var profileModIds = _facade.GetAllProfileModIds();
                _currentMods = _currentMods.Where(m => !profileModIds.Contains(m.Id)).ToList();
            }

            dgvMods.ItemsSource = null;
            dgvMods.ItemsSource = _currentMods;
            LoadCategoryFilter();
            UpdateNoModsMessage(null);
            UpdateStatusBar();
        }

        private void LoadCategoryFilter()
        {
            cmbCategory.ItemsSource = new List<string> { "Все категории", "Моды", "Текстуры", "Команды", "Дата-паки", "Шейдеры" };
            cmbCategory.SelectedIndex = 0;
        }

        private void LoadProfiles()
        {
            _currentProfiles = _facade.GetAllProfiles();
            lbProfiles.ItemsSource = null;
            lbProfiles.ItemsSource = _currentProfiles;
            UpdateStatusBar();
        }

        private Mod GetSelectedMod()
        {
            return dgvMods.SelectedItem as Mod;
        }

        private void btnAddMod_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл мода",
                Filter = "Mod files (*.zip;*.jar;*.rar)|*.zip;*.jar;*.rar|All files (*.*)|*.*",
                Multiselect = true
            };
            if (dialog.ShowDialog() == true)
            {
                var paramWindow = new ImportModWindow { Owner = this };
                if (paramWindow.ShowDialog() != true)
                    return;

                var category = paramWindow.SelectedCategory;
                var tags = paramWindow.SelectedTags;
                var version = paramWindow.SelectedVersion;

                foreach (var file in dialog.FileNames)
                {
                    _facade.ImportModAsync(file, category, tags, version).ContinueWith(t =>
                    {
                        if (t.IsFaulted)
                            Dispatcher.Invoke(() => MessageBox.Show($"Ошибка импорта: {t.Exception?.InnerException?.Message}"));
                    }).Wait();
                }
                LoadMods();
            }
        }

        private void btnDeleteMod_Click(object sender, RoutedEventArgs e)
        {
            var mods = dgvMods.SelectedItems.Cast<Mod>().ToList();
            if (mods.Count == 0)
            {
                MessageBox.Show("Выберите моды для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var msg = mods.Count == 1
                ? $"Удалить мод '{mods[0].Name}'?"
                : $"Удалить {mods.Count} модов?";
            if (MessageBox.Show(msg, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                foreach (var mod in mods)
                    _facade.DeleteMod(mod);
                LoadMods();
            }
        }

        private void btnActivateMod_Click(object sender, RoutedEventArgs e)
        {
            var mod = GetSelectedMod();
            if (mod == null)
            {
                MessageBox.Show("Выберите мод для активации.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var conflicts = _facade.CheckConflicts(_currentMods.Where(m => m.IsActive && m.Id != mod.Id).ToList(), new FileNameConflictStrategy());
            var relatedConflicts = conflicts.Where(c => c.Mod1.Id == mod.Id || c.Mod2.Id == mod.Id).ToList();
            if (relatedConflicts.Any())
            {
                var msg = "Обнаружены конфликты:\n" + string.Join("\n", relatedConflicts.Select(c => $"- {c.Mod1.Name} <-> {c.Mod2.Name}: {c.Reason}"));
                if (MessageBox.Show(msg + "\n\nПродолжить активацию?", "Конфликт", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;
            }

            _facade.ActivateMod(mod);
            LoadMods();
        }

        private void btnDeactivateMod_Click(object sender, RoutedEventArgs e)
        {
            var mod = GetSelectedMod();
            if (mod == null)
            {
                MessageBox.Show("Выберите мод для деактивации.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _facade.DeactivateMod(mod);
            LoadMods();
        }

        private void btnActivateAll_Click(object sender, RoutedEventArgs e)
        {
            _facade.ActivateAllMods();
            LoadMods();
        }

        private void btnDeactivateAll_Click(object sender, RoutedEventArgs e)
        {
            _facade.DeactivateAllMods();
            LoadMods();
        }

        private void chkActive_Click(object sender, RoutedEventArgs e)
        {
            var checkBox = sender as System.Windows.Controls.CheckBox;
            if (checkBox == null) return;
            var mod = checkBox.DataContext as Mod;
            if (mod == null) return;

            if (mod.IsActive)
                _facade.ActivateMod(mod);
            else
                _facade.DeactivateMod(mod);
        }

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            var query = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(query) || query == "Поиск...")
            {
                LoadMods();
                return;
            }
            _currentMods = _facade.ModService.SearchMods(query);
            dgvMods.ItemsSource = null;
            dgvMods.ItemsSource = _currentMods;
            UpdateNoModsMessage(null);
        }

        private void btnCreateProfile_Click(object sender, RoutedEventArgs e)
        {
            var form = new CreateProfileWindow { Owner = this };
            if (form.ShowDialog() == true)
            {
                _facade.ProfileService.AddProfile(new Profile
                {
                    Name = form.ProfileName,
                    Description = form.ProfileDescription,
                    CreatedDate = DateTime.Now
                });
                LoadProfiles();
            }
        }

        private void btnDeleteProfile_Click(object sender, RoutedEventArgs e)
        {
            if (lbProfiles.SelectedItem is not Profile profile)
            {
                MessageBox.Show("Выберите профиль для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show($"Удалить профиль '{profile.Name}'?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _facade.ProfileService.DeleteProfile(profile.Id);
                LoadProfiles();
                dgvProfileMods.ItemsSource = null;
                _selectedProfile = null;
            }
        }

        private void lbProfiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbProfiles.SelectedItem is not Profile profile)
            {
                dgvProfileMods.ItemsSource = null;
                _selectedProfile = null;
                return;
            }
            _selectedProfile = profile;
            LoadProfileMods();
        }

        private void LoadProfileMods()
        {
            if (_selectedProfile == null) return;
            var mods = _facade.GetModsForProfile(_selectedProfile.Id);
            _selectedProfile.Mods = mods;
            dgvProfileMods.ItemsSource = null;
            dgvProfileMods.ItemsSource = mods;
        }

        private void UpdateStatusBar()
        {
            var modCount = _currentMods?.Count ?? 0;
            var profileCount = _currentProfiles?.Count ?? 0;
            var loaded = _loadedProfile != null ? $" | Сборка: {_loadedProfile.Name}" : "";
            statusLabel.Text = $"Модов: {modCount} | Профилей: {profileCount}{loaded} | Перетащите файлы модов в окно для импорта.";
        }

        private void btnLoadProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProfile == null)
            {
                MessageBox.Show("Выберите профиль для загрузки.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _loadedProfile = _selectedProfile;
            _facade.ActivateProfile(_selectedProfile);
            LoadMods();
            LoadProfileMods();
            UpdateStatusBar();
            MessageBox.Show($"Сборка '{_selectedProfile.Name}' загружена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnUnloadProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProfile == null)
            {
                MessageBox.Show("Выберите профиль для выгрузки.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _facade.DeactivateProfile(_selectedProfile);
            _loadedProfile = null;
            LoadMods();
            LoadProfileMods();
            UpdateStatusBar();
            MessageBox.Show($"Сборка '{_selectedProfile.Name}' выгружена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void btnAddModToProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProfile == null)
            {
                MessageBox.Show("Выберите профиль.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var choice = MessageBox.Show("Добавить мод из программы?", "Добавление в сборку",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (choice == MessageBoxResult.Yes)
            {
                var window = new SelectModWindow(_currentMods) { Owner = this };
                if (window.ShowDialog() == true)
                {
                    _facade.AddModToProfile(window.SelectedMod.Id, _selectedProfile.Id);
                    LoadProfileMods();
                }
            }
            else
            {
                var dialog = new OpenFileDialog
                {
                    Title = "Выберите файл мода для сборки",
                    Filter = "Mod files (*.zip;*.jar;*.rar)|*.zip;*.jar;*.rar|All files (*.*)|*.*"
                };
                if (dialog.ShowDialog() == true)
                {
                    var filePath = dialog.FileName;
                    var ext = Path.GetExtension(filePath)?.ToLowerInvariant();

                    if (ext == ".zip" || ext == ".rar")
                    {
                        var extractDir = Path.Combine(Path.GetTempPath(), "gmm_" + Path.GetFileNameWithoutExtension(filePath));
                        try
                        {
                            Directory.CreateDirectory(extractDir);
                            if (ext == ".zip")
                                ZipFile.ExtractToDirectory(filePath, extractDir);
                            else
                                ArchiveFactory.WriteToDirectory(filePath, extractDir, new ExtractionOptions { ExtractFullPath = true, Overwrite = true });

                            var jarFiles = Directory.GetFiles(extractDir, "*.jar", SearchOption.AllDirectories);
                            foreach (var jar in jarFiles)
                            {
                                var mod = await _facade.ImportModAsync(jar);
                                _facade.AddModToProfile(mod.Id, _selectedProfile.Id);
                            }
                        }
                        finally
                        {
                            if (Directory.Exists(extractDir))
                                Directory.Delete(extractDir, true);
                        }
                    }
                    else
                    {
                        var mod = await _facade.ImportModAsync(filePath);
                        _facade.AddModToProfile(mod.Id, _selectedProfile.Id);
                    }

                    LoadMods();
                    LoadProfileMods();
                }
            }
        }

        private void btnRemoveModFromProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProfile == null)
            {
                MessageBox.Show("Выберите профиль.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (dgvProfileMods.SelectedItem is not Mod mod)
            {
                MessageBox.Show("Выберите мод в профиле.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _facade.RemoveModFromProfile(mod.Id, _selectedProfile.Id);
            LoadProfileMods();
        }

        private void btnCheckConflicts_Click(object sender, RoutedEventArgs e)
        {
            var strategy = new FileNameConflictStrategy();
            var conflicts = _facade.CheckConflicts(_currentMods, strategy);
            if (conflicts.Count == 0)
            {
                MessageBox.Show("Конфликтов не обнаружено.", "Результат", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var msg = string.Join("\n", conflicts.Select(c => $"- {c.Mod1.Name} <-> {c.Mod2.Name}: {c.Reason}"));
            MessageBox.Show($"Обнаружены конфликты ({conflicts.Count}):\n{msg}", "Конфликты", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void MainWindow_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private async void MainWindow_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                foreach (var file in files)
                {
                    try
                    {
                        await _facade.ImportModAsync(file);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка импорта {Path.GetFileName(file)}: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                LoadMods();
            }
        }

        private void btnShowLogs_Click(object sender, RoutedEventArgs e)
        {
            var logs = _facade.GetOperationLogs();
            var window = new LogsWindow(logs) { Owner = this };
            window.ShowDialog();
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void btnAbout_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Менеджер игровых модификаций\nКурсовая работа\nСтудент: Сушкова Варвара\nГруппа ИСПкд-243",
                "О программе", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void txtSearch_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtSearch.Text == "Поиск...")
                txtSearch.Text = "";
        }

        private void txtSearch_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
                txtSearch.Text = "Поиск...";
        }

        private void btnApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            var category = cmbCategory.SelectedItem?.ToString();
            if (category == "Все категории" || string.IsNullOrEmpty(category))
                category = null;
            var tags = cmbFilterTag.SelectedItem?.ToString();
            var version = txtFilterVersion.Text.Trim();
            if (string.IsNullOrEmpty(version))
                version = null;

            if (category == null && tags == null && version == null)
            {
                LoadMods();
                return;
            }

            _currentMods = _facade.ModService.FilterByAll(category, tags, version);
            dgvMods.ItemsSource = null;
            dgvMods.ItemsSource = _currentMods;
            UpdateNoModsMessage(category);
        }

        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            cmbCategory.SelectedIndex = 0;
            cmbFilterTag.SelectedIndex = -1;
            txtFilterVersion.Text = "";
            LoadMods();
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {

        }

        private void MenuItem_Click_1(object sender, RoutedEventArgs e)
        {

        }

        private void dgvMods_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void dgvProfileMods_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void cmbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
        }

        private void UpdateNoModsMessage(string category)
        {
            if (_currentMods.Count == 0)
            {
                if (!string.IsNullOrEmpty(category))
                    txtNoMods.Text = $"Не найден мод «{category}» категории";
                else
                    txtNoMods.Text = "Моды не найдены";
                txtNoMods.Visibility = Visibility.Visible;
            }
            else
            {
                txtNoMods.Visibility = Visibility.Collapsed;
            }
        }
    }
}
