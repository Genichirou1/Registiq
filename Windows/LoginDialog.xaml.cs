using System.Threading.Tasks;
using System.Windows;
using Registiq.Services;
using Registiq.Properties;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Localization;
using System.Globalization;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using iNKORE.UI.WPF.Modern.Helpers.Styles;

namespace Registiq.Dialogs
{
    public partial class LoginDialog : Window
    {
        public string LoggedInUsername { get; private set; }
        private readonly DatabaseService _databaseService;

        public LoginDialog()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            LoadUser();
            ApplySavedTheme();

            btnLogin.IsEnabled = false;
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

        private async void LoadUser()
        {
            var users = await _databaseService.GetAllUsersAsync();
            if (users.Count > 0)
            {
                LoggedInUsername = users[0].Username ?? "Admin";
                txtUsername.Text = LoggedInUsername; 
                txtWelcome.Text = string.Format(FindResource("LoginWelcome") as string, LoggedInUsername);
            }
        }

        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ValidateForm();
        }

        private void ValidateForm()
        {
            bool isValid = !string.IsNullOrWhiteSpace(txtPassword.Password);
            btnLogin.IsEnabled = isValid;
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show(FindResource("PasswordRequired") as string);
                return;
            }

            bool isValid = await RegistrationDialog.ValidateCredentialsAsync(LoggedInUsername, txtPassword.Password);
            if (isValid)
            {
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show(FindResource("InvalidCredentials") as string);
                txtPassword.Password = "";
                txtPassword.Focus();
            }
        }
    }
} 