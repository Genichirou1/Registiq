using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Registiq.Entities;
using Registiq.Services;
using Registiq.Properties;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using iNKORE.UI.WPF.Modern.Helpers.Styles;

namespace Registiq.Dialogs
{
    public partial class RegistrationDialog : Window
    {
        public string RegisteredUsername { get; private set; }
        public User RegisteredUser { get; private set; }
        private readonly DatabaseService _databaseService;
        
        public RegistrationDialog()
        {
            try
            {
                InitializeComponent();
                _databaseService = new DatabaseService();
                btnRegister.IsEnabled = false;
                ApplySavedTheme();

            }
            catch (Exception ex)
            {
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

        private void TxtUsername_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ValidateForm();
        }

        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ValidateForm();
        }

        private void TxtConfirmPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ValidateForm();
        }

        private void ValidateForm()
        {
            bool isValid = !string.IsNullOrWhiteSpace(txtUsername.Text) &&
                          !string.IsNullOrWhiteSpace(txtPassword.Password) &&
                          !string.IsNullOrWhiteSpace(txtConfirmPassword.Password) &&
                          txtPassword.Password == txtConfirmPassword.Password;

            btnRegister.IsEnabled = isValid;
            txtError.Visibility = Visibility.Collapsed;
        }

        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                ShowError(FindResource("UsernameRequired") as string);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                ShowError(FindResource("PasswordRequired") as string);
                return;
            }

            if (txtPassword.Password != txtConfirmPassword.Password)
            {
                ShowError(FindResource("PasswordsDoNotMatch") as string);
                return;
            }

            try
            {
                bool userExists = await _databaseService.UserExistsAsync(txtUsername.Text);
                if (userExists)
                {
                    ShowError(FindResource("UserExists") as string);
                    return;
                }

                var user = new User
                {
                    Username = txtUsername.Text.Trim(),
                    PasswordHash = HashPassword(txtPassword.Password),
                    Role = UserRoleHelper.Owner
                };

                bool success = await _databaseService.CreateUserAsync(user, isBootstrap: true);
                if (success)
                {
                    RegisteredUsername = user.Username;
                    RegisteredUser = user;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    ShowError(FindResource("UserCreationError") as string);
                }
            }
            catch (Exception ex)
            {
                ShowError(string.Format(FindResource("SaveError") as string, ex.Message));
            }
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }

        public static async Task<bool> IsFirstRunAsync()
        {
            using (var databaseService = new DatabaseService())
            {
                var users = await databaseService.GetAllUsersAsync();
                return users.Count == 0;
            }
        }

        public static async Task<User?> ValidateCredentialsAsync(string username, string password)
        {
            using (var databaseService = new DatabaseService())
            {
                var user = await databaseService.GetUserByUsernameAsync(username);
                if (user == null)
                    return null;

                var inputPasswordHash = HashPassword(password);
                return user.PasswordHash == inputPasswordHash ? user : null;
            }
        }

        private static string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }
    }
} 
