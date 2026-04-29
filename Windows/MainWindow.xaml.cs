using iNKORE.UI.WPF.Modern.Controls;
using iNKORE.UI.WPF.Modern.Media.Animation;
using Registiq.Pages;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Registiq.Localization;
using Registiq.Dialogs;
using Registiq.Properties;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using System.Globalization;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;
using Frame = iNKORE.UI.WPF.Modern.Controls.Frame;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using iNKORE.UI.WPF.Modern.Helpers.Styles;
using Registiq.Entities;
using Registiq.Services;

namespace Registiq
{
    public partial class MainWindow : Window
    {
        private string _loggedInUsername;
        private User _currentUser;

        public MainWindow()
        {
            InitializeComponent();
            ApplyNavigationPanePosition();
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ApplySavedTheme();
            _ = InitializeAsync();
        }

        public void ApplyNavigationPanePosition()
        {
            if (nvMain != null)
            {
                nvMain.PaneDisplayMode = Settings.Default.NavigationPanePosition == "Top"
                    ? NavigationViewPaneDisplayMode.Top
                    : NavigationViewPaneDisplayMode.Auto;
            }
        }

        private void ApplySavedTheme()
        {
            string savedTheme = Settings.Default.AppTheme ?? "Mica";
            BackdropType type = BackdropType.Mica;

            switch (savedTheme)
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

            WindowHelper.SetSystemBackdropType(this, type);
        }

        private async Task InitializeAsync()
        {
            try
            {
                using (var databaseService = new DatabaseService())
                {
                    await databaseService.NormalizeUsersAsync();
                }

                var authResult = await CheckAuthenticationAsync();
                
                if (!authResult)
                {
                    Application.Current.Shutdown();
                    return;
                }
                
                ShowStartPage();
            }
            catch (Exception ex)
            {
            }
        }

        private async Task<bool> CheckAuthenticationAsync()
        {
            try
            {
                if (await RegistrationDialog.IsFirstRunAsync())
                {
                    var registrationDialog = new RegistrationDialog();
                    registrationDialog.Owner = this;
                    if (registrationDialog.ShowDialog() != true)
                    {
                        return false;
                    }
                    _loggedInUsername = registrationDialog.RegisteredUsername;
                    _currentUser = registrationDialog.RegisteredUser;
                }
                else
                {
                    var loginDialog = new LoginDialog();
                    loginDialog.Owner = this;
                    if (loginDialog.ShowDialog() != true)
                    {
                        return false;
                    }
                    _loggedInUsername = loginDialog.LoggedInUsername;
                    _currentUser = loginDialog.LoggedInUser;
                }

                UserSession.CurrentUser = _currentUser;
                
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        private void ShowStartPage()
        {
            nvMain.Visibility = Visibility.Collapsed;
            startFrame.Visibility = Visibility.Visible;

            var startPage = new StartPage();

            if (!string.IsNullOrWhiteSpace(_loggedInUsername))
                startPage.SetUsername(_loggedInUsername);

            startPage.SectionSelected += OnSectionSelected;
            startFrame.Content = startPage;
        }

        private void OnSectionSelected(string sectionTag)
        {
            startFrame.Visibility = Visibility.Collapsed;
            nvMain.Visibility = Visibility.Visible;
            
            SelectNavigationItem(sectionTag);
        }

        private void SelectNavigationItem(string tag)
        {
            foreach (NavigationViewItem item in nvMain.MenuItems)
            {
                if (item.Tag?.ToString() == tag)
                {
                    nvMain.SelectedItem = item;
                    break;
                }
            }
            
            foreach (NavigationViewItem item in nvMain.FooterMenuItems)
            {
                if (item.Tag?.ToString() == tag)
                {
                    nvMain.SelectedItem = item;
                    break;
                }
            }
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            var selectedItem = nvMain.SelectedItem as NavigationViewItem;
            if (selectedItem != null)
            {
                string tag = selectedItem.Tag.ToString();
                if (tag == "BackToStart")
                {
                    ShowStartPage();
                    return;
                }

                switch (tag)
                {
                    case "Equipment":
                        NavigateToPage(new EquipmentPage());
                        break;
                    case "Inventory":
                        NavigateToPage(new InventoryPage());
                        break;
                    case "Repair":
                        NavigateToPage(new RepairPage());
                        break;
                    case "Supplies":
                        NavigateToPage(new SupplyPage());
                        break;
                    case "Employees":
                        NavigateToPage(new EmployersPage());
                        break;
                    case "Statistics":
                        NavigateToPage(new StatisticsPage());
                        break;
                    case "Reports":
                        NavigateToPage(new ReportsPage());
                        break;
                    case "Settings":
                        NavigateToPage(new SettingsPage(_currentUser));
                        break;
                    case "Logout":
                        _ = LogoutAsync();
                        break;
                }
            }
        }

        public void NavigateToPage(Page page)
        {
            contentFrame.Navigate(page, null, new EntranceNavigationTransitionInfo());
        }

        private async Task LogoutAsync()
        {
            var result = MessageBox.Show(
                FindResource("LogoutConfirm") as string,
                FindResource("Confirm") as string,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                SelectNavigationItem("Settings");
                return;
            }

            _loggedInUsername = string.Empty;
            _currentUser = null;
            UserSession.CurrentUser = null;
            contentFrame.Content = null;
            nvMain.Visibility = Visibility.Collapsed;
            startFrame.Content = null;

            var authResult = await CheckAuthenticationAsync();
            if (!authResult)
            {
                Application.Current.Shutdown();
                return;
            }

            ShowStartPage();
        }
    }
}
