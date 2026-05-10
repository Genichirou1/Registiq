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
using System.Windows.Media.Animation;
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
        private readonly Queue<SnackbarMessage> _snackbarQueue = new();
        private CancellationTokenSource _snackbarCancellationTokenSource = new();
        private bool _isProcessingSnackbarQueue;

        public MainWindow()
        {
            InitializeComponent();
            ApplyNavigationPanePosition();
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ApplySavedTheme();
            SnackbarService.Requested += OnSnackbarRequested;
            Closed += MainWindow_Closed;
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
                await SchemaUpdater.EnsureInventoryCardSchemaAsync();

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
                    case "Movements":
                        NavigateToPage(new MovementHistoryPage());
                        break;
                    case "Reports":
                        NavigateToPage(new ReportsPage());
                        break;
                    case "RoomMap":
                        NavigateToPage(new RoomMapPage());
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

        private void OnSnackbarRequested(object sender, SnackbarMessage snackbarMessage)
        {
            _snackbarQueue.Enqueue(snackbarMessage);

            if (!_isProcessingSnackbarQueue)
            {
                _ = ProcessSnackbarQueueAsync();
            }
        }

        private async Task ProcessSnackbarQueueAsync()
        {
            _isProcessingSnackbarQueue = true;

            try
            {
                while (_snackbarQueue.Count > 0)
                {
                    var snackbarMessage = _snackbarQueue.Dequeue();
                    await ShowSnackbarAsync(snackbarMessage);
                }
            }
            finally
            {
                _isProcessingSnackbarQueue = false;
            }
        }

        private async Task ShowSnackbarAsync(SnackbarMessage snackbarMessage)
        {
            ResetSnackbarCancellation();
            ApplySnackbarVisuals(snackbarMessage);

            SnackbarHost.Visibility = Visibility.Visible;
            await AnimateSnackbarAsync(show: true);

            try
            {
                await Task.Delay(snackbarMessage.Duration, _snackbarCancellationTokenSource.Token);
            }
            catch (TaskCanceledException)
            {
            }

            await AnimateSnackbarAsync(show: false);
            SnackbarHost.Visibility = Visibility.Collapsed;
        }

        private void ApplySnackbarVisuals(SnackbarMessage snackbarMessage)
        {
            SnackbarTitleText.Text = snackbarMessage.Title ?? string.Empty;
            SnackbarTitleText.Visibility = string.IsNullOrWhiteSpace(snackbarMessage.Title)
                ? Visibility.Collapsed
                : Visibility.Visible;
            SnackbarMessageText.Text = snackbarMessage.Message;

            string brushKey;
            string icon;

            switch (snackbarMessage.Type)
            {
                case SnackbarType.Success:
                    brushKey = "SystemFillColorSuccessBrush";
                    icon = "\uE73E";
                    break;
                case SnackbarType.Warning:
                    brushKey = "SystemFillColorCautionBrush";
                    icon = "\uE7BA";
                    break;
                case SnackbarType.Error:
                    brushKey = "SystemFillColorCriticalBrush";
                    icon = "\uEA39";
                    break;
                default:
                    brushKey = "SystemFillColorAttentionBrush";
                    icon = "\uE946";
                    break;
            }

            SnackbarHost.SetResourceReference(Border.BackgroundProperty, brushKey);
            SnackbarIconText.Text = icon;
        }

        private async Task AnimateSnackbarAsync(bool show)
        {
            var opacityAnimation = new DoubleAnimation
            {
                To = show ? 1 : 0,
                Duration = TimeSpan.FromMilliseconds(show ? 220 : 180),
                EasingFunction = new CubicEase
                {
                    EasingMode = show ? EasingMode.EaseOut : EasingMode.EaseIn
                }
            };

            var translateAnimation = new DoubleAnimation
            {
                To = show ? 0 : 32,
                Duration = opacityAnimation.Duration,
                EasingFunction = opacityAnimation.EasingFunction
            };

            SnackbarHost.BeginAnimation(OpacityProperty, opacityAnimation);
            SnackbarTransform.BeginAnimation(TranslateTransform.YProperty, translateAnimation);

            await Task.Delay(opacityAnimation.Duration.TimeSpan);
        }

        private void SnackbarCloseButton_Click(object sender, RoutedEventArgs e)
        {
            _snackbarCancellationTokenSource.Cancel();
        }

        private void ResetSnackbarCancellation()
        {
            _snackbarCancellationTokenSource.Cancel();
            _snackbarCancellationTokenSource.Dispose();
            _snackbarCancellationTokenSource = new CancellationTokenSource();
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            SnackbarService.Requested -= OnSnackbarRequested;
            _snackbarCancellationTokenSource.Cancel();
            _snackbarCancellationTokenSource.Dispose();
        }
    }
}
