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
using Registiq.Entities;

namespace Registiq.Dialogs
{
    public partial class LoginDialog : Window
    {
        public string LoggedInUsername { get; private set; }
        public User LoggedInUser { get; private set; }
        private readonly DatabaseService _databaseService;

        public LoginDialog()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            ApplySavedTheme();

            btnLogin.IsEnabled = false;
            txtWelcome.Text = FindResource("EnterCredentials") as string;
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

        private void TxtUsername_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ValidateForm();
        }

        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ValidateForm();
        }

        private void ValidateForm()
        {
            bool isValid = !string.IsNullOrWhiteSpace(txtUsername.Text) &&
                           !string.IsNullOrWhiteSpace(txtPassword.Password);
            btnLogin.IsEnabled = isValid;
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show(FindResource("PasswordRequired") as string);
                return;
            }

            var user = await RegistrationDialog.ValidateCredentialsAsync(txtUsername.Text.Trim(), txtPassword.Password);
            if (user != null)
            {
                LoggedInUsername = user.Username;
                LoggedInUser = user;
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
