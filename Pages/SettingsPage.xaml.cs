using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;
using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Localization;
using Registiq.Properties;
using System.Windows.Controls;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using System.Timers;
using Timer = System.Timers.Timer;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using iNKORE.UI.WPF.Modern.Helpers.Styles;
using Registiq.Dialogs;
using Registiq.Entities;
using Registiq.Services;
using System.Collections.Generic;
using System.Linq;

namespace Registiq.Pages
{
    public partial class SettingsPage : Page
    {
        private readonly User _currentUser;
        private readonly DatabaseService _databaseService;
        private List<User> _users = new();

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        private Timer autoBackupTimer;
        private string autoBackupFrequency = "Daily";

        public SettingsPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _databaseService = new DatabaseService();
            Unloaded += SettingsPage_Unloaded;
            LanguageComboBox.Items.Clear();
            LanguageComboBox.SelectedValuePath = "Tag";
            LanguageComboBox.Items.Add(new ComboBoxItem { Content = GetString("English"), Tag = "en-US" });
            LanguageComboBox.Items.Add(new ComboBoxItem { Content = GetString("Russian"), Tag = "ru-RU" });
            LanguageComboBox.SelectedValue = Settings.Default.AppCulture;
            OpenExcelAfterExportCheckBox.IsChecked = Settings.Default.OpenExcelAfterExport;
            NavigationPositionComboBox.SelectedValuePath = "Tag";
            NavigationPositionComboBox.SelectedValue = Settings.Default.NavigationPanePosition ?? "Left";
            AutoBackupCheckBox.IsChecked = Settings.Default.AutoBackupEnabled;
            autoBackupFrequency = Settings.Default.AutoBackupFrequency ?? "Daily";
            foreach (ComboBoxItem item in BackupFrequencyComboBox.Items)
            {
                if ((string)item.Tag == autoBackupFrequency)
                {
                    BackupFrequencyComboBox.SelectedItem = item;
                    break;
                }
            }
            BackupFrequencyComboBox.SelectionChanged += BackupFrequencyComboBox_SelectionChanged;
            SetupAutoBackupTimer();
            string savedTheme = Settings.Default.AppTheme ?? "Mica";
            foreach (ComboBoxItem item in ThemeComboBox.Items)
            {
                if ((string)item.Tag == savedTheme)
                {
                    ThemeComboBox.SelectedItem = item;
                    break;
                }
            }
            SetMainWindowBackdrop(savedTheme);
            ConfigureUserManagement();
        }

        private async void ConfigureUserManagement()
        {
            bool canManageUsers = UserRoleHelper.CanManageUsers(_currentUser);
            UsersManagementSection.Visibility = canManageUsers ? Visibility.Visible : Visibility.Collapsed;

            if (!canManageUsers)
            {
                return;
            }

            await LoadUsersAsync();
        }

        private async System.Threading.Tasks.Task LoadUsersAsync()
        {
            _users = await _databaseService.GetAllUsersAsync();
            UsersListView.ItemsSource = null;
            UsersListView.ItemsSource = _users;
            UpdateUserButtons();
        }

        private void UsersListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateUserButtons();
        }

        private void UpdateUserButtons()
        {
            if (!UserRoleHelper.CanManageUsers(_currentUser))
            {
                AddUserButton.IsEnabled = false;
                EditUserButton.IsEnabled = false;
                DeleteUserButton.IsEnabled = false;
                return;
            }

            AddUserButton.IsEnabled = true;

            if (UsersListView.SelectedItem is not User selectedUser)
            {
                EditUserButton.IsEnabled = false;
                DeleteUserButton.IsEnabled = false;
                return;
            }

            EditUserButton.IsEnabled = UserRoleHelper.CanEditUser(_currentUser, selectedUser, selectedUser.Role);
            DeleteUserButton.IsEnabled = UserRoleHelper.CanDeleteUser(_currentUser, selectedUser);
        }

        private async void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new UserEditDialog(_currentUser)
            {
                Owner = Window.GetWindow(this)
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            bool success = await _databaseService.CreateUserAsync(dialog.ResultUser, _currentUser);
            if (!success)
            {
                MessageBox.Show(GetString("UserOperationFailed"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await LoadUsersAsync();
        }

        private async void EditUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersListView.SelectedItem is not User selectedUser)
            {
                MessageBox.Show(GetString("SelectUser"), GetString("Information"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new UserEditDialog(_currentUser, selectedUser)
            {
                Owner = Window.GetWindow(this)
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            bool success = await _databaseService.UpdateUserAsync(dialog.ResultUser, _currentUser);
            if (!success)
            {
                MessageBox.Show(GetString("UserOperationFailed"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await LoadUsersAsync();
        }

        private async void DeleteUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersListView.SelectedItem is not User selectedUser)
            {
                MessageBox.Show(GetString("SelectUser"), GetString("Information"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirmation = MessageBox.Show(
                string.Format(GetString("DeleteUserConfirm"), selectedUser.Username),
                GetString("Confirm"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirmation != MessageBoxResult.Yes)
            {
                return;
            }

            bool success = await _databaseService.DeleteUserAsync(selectedUser.UserId, _currentUser);
            if (!success)
            {
                MessageBox.Show(GetString("UserDeleteFailed"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await LoadUsersAsync();
        }

        private void BackupButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
                if (!Directory.Exists(backupDir))
                    Directory.CreateDirectory(backupDir);
                string backupFile = System.IO.Path.Combine(backupDir, $"Registiq_Data_backup_{timestamp}.db");
                string dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Registiq.db");
                if (File.Exists(dbPath))
                {
                    File.Copy(dbPath, backupFile, true);
                    MessageBox.Show(GetString("SaveSuccess"), GetString("Success"), MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(GetString("LoadError"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(GetString("SaveError") + ": " + ex.Message, GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LanguageComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string selectedCulture = selectedItem.Tag.ToString();

                if (Settings.Default.AppCulture != selectedCulture)
                {
                    LocalizationManager.Instance.SetCulture(selectedCulture);
                    Settings.Default.AppCulture = selectedCulture;
                    Settings.Default.Save();
                    LanguageComboBox.Items.Clear();
                    LanguageComboBox.SelectedValuePath = "Tag";
                    LanguageComboBox.Items.Add(new ComboBoxItem { Content = GetString("English"), Tag = "en-US" });
                    LanguageComboBox.Items.Add(new ComboBoxItem { Content = GetString("Russian"), Tag = "ru-RU" });
                    LanguageComboBox.SelectedValue = Settings.Default.AppCulture;
                }
            }
        }

        private void OpenExcelAfterExportCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            Settings.Default.OpenExcelAfterExport = true;
            Settings.Default.Save();
        }

        private void OpenExcelAfterExportCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            Settings.Default.OpenExcelAfterExport = false;
            Settings.Default.Save();
        }

        private void NavigationPositionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NavigationPositionComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string pos = selectedItem.Tag.ToString();
                Settings.Default.NavigationPanePosition = pos;
                Settings.Default.Save();
                (Application.Current.MainWindow as MainWindow)?.ApplyNavigationPanePosition();
            }
        }

        private void RestoreBackupButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string backupsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");

                if (!Directory.Exists(backupsPath))
                {
                    Directory.CreateDirectory(backupsPath);
                }

                var dialog = new OpenFileDialog
                {
                    Title = GetString("RestoreBackup"),
                    Filter = GetString("BackupFilter"),
                    InitialDirectory = backupsPath 
                };

                if (dialog.ShowDialog() == true)
                {
                    string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Registiq.db");

                    if (File.Exists(dbPath))
                        File.Delete(dbPath);

                    File.Copy(dialog.FileName, dbPath, true);
                    MessageBox.Show(GetString("RestoreSuccess"), GetString("Success"),
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(GetString("RestoreError") + ": " + ex.Message,
                               GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AutoBackupCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            Settings.Default.AutoBackupEnabled = true;
            Settings.Default.Save();
            SetupAutoBackupTimer();
        }

        private void AutoBackupCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            Settings.Default.AutoBackupEnabled = false;
            Settings.Default.Save();
            if (autoBackupTimer != null)
                autoBackupTimer.Stop();
        }

        private void BackupFrequencyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BackupFrequencyComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                autoBackupFrequency = (string)selectedItem.Tag;
                Settings.Default.AutoBackupFrequency = autoBackupFrequency;
                Settings.Default.Save();
                SetupAutoBackupTimer();
            }
        }

        private void SetupAutoBackupTimer()
        {
            if (autoBackupTimer != null)
            {
                autoBackupTimer.Stop();
                autoBackupTimer.Dispose();
            }
            if (!Settings.Default.AutoBackupEnabled || string.IsNullOrEmpty(Settings.Default.AutoBackupFolder))
                return;
            autoBackupTimer = new Timer(GetIntervalFromFrequency(Settings.Default.AutoBackupFrequency ?? "Daily"));
            autoBackupTimer.Elapsed += (s, e) => Dispatcher.Invoke(() => PerformAutoBackup());
            autoBackupTimer.AutoReset = true;
            autoBackupTimer.Start();
        }

        private double GetIntervalFromFrequency(string freq)
        {
            switch (freq)
            {
                case "Every30Min": return 30 * 60 * 1000;
                case "Every1Hour": return 60 * 60 * 1000;
                case "Every3Hours": return 3 * 60 * 60 * 1000;
                case "Every12Hours": return 12 * 60 * 60 * 1000;
                case "Daily": return 24 * 60 * 60 * 1000;
                case "Weekly": return 7L * 24 * 60 * 60 * 1000;
                case "Monthly": return 30L * 24 * 60 * 60 * 1000;
                default: return 24 * 60 * 60 * 1000;
            }
        }

        private void PerformAutoBackup()
        {
            try
            {
                string dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Registiq.db");
                if (!File.Exists(dbPath)) return;
                string backupDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
                if (!Directory.Exists(backupDir))
                    Directory.CreateDirectory(backupDir);
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupFile = System.IO.Path.Combine(backupDir, $"Registiq_AutoBackup_{timestamp}.db");
                File.Copy(dbPath, backupFile, true);
            }
            catch 
            {

            }
        }

        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ThemeComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string theme = (string)selectedItem.Tag;
                Settings.Default.AppTheme = theme;
                Settings.Default.Save();
                SetMainWindowBackdrop(theme);
            }
        }

        private void SetMainWindowBackdrop(string theme)
        {
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow == null) return;

            BackdropType type = BackdropType.Mica;

            switch (theme)
            {
                case "Mica":
                    type = BackdropType.Mica;
                    break;
                case "Tabbed":
                    type = BackdropType.Tabbed;
                    break;
                case "Acrylic":
                    type = BackdropType.Acrylic;
                    break;
                case "Acrylic10":
                    type = BackdropType.Acrylic10;
                    break;
                case "Acrylic11":
                    type = BackdropType.Acrylic11;
                    break;
            }

            WindowHelper.SetSystemBackdropType(mainWindow, type);
        }

        private void SettingsPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _databaseService.Dispose();
        }
    }
} 
