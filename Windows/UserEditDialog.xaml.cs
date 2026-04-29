using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Registiq.Entities;
using Registiq.Properties;
using Registiq.Services;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using iNKORE.UI.WPF.Modern.Helpers.Styles;

namespace Registiq.Dialogs
{
    public partial class UserEditDialog : Window
    {
        private readonly bool _isEditMode;
        private readonly User _sourceUser;
        private readonly User _actingUser;

        public User ResultUser { get; private set; }

        public UserEditDialog(User actingUser, User? userToEdit = null)
        {
            InitializeComponent();
            _actingUser = actingUser;
            _isEditMode = userToEdit != null;
            _sourceUser = userToEdit ?? new User();

            ApplySavedTheme();
            LoadRoles();
            LoadForm();
            ValidateForm();
        }

        private void ApplySavedTheme()
        {
            string savedTheme = Settings.Default.AppTheme ?? "Mica";
            BackdropType type = BackdropType.Mica;

            switch (savedTheme)
            {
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

        private void LoadRoles()
        {
            cmbRole.Items.Clear();

            foreach (var role in UserRoleHelper.AllRoles.Where(role => UserRoleHelper.CanAssignRole(_actingUser, role)))
            {
                cmbRole.Items.Add(new ComboBoxItem
                {
                    Content = role,
                    Tag = role
                });
            }
        }

        private void LoadForm()
        {
            txtTitle.Text = _isEditMode
                ? FindResource("EditUser") as string
                : FindResource("AddUser") as string;

            txtUsername.Text = _sourceUser.Username ?? string.Empty;
            txtPasswordHint.Visibility = _isEditMode ? Visibility.Visible : Visibility.Collapsed;

            string roleToSelect = UserRoleHelper.NormalizeRole(_sourceUser.Role);
            foreach (ComboBoxItem item in cmbRole.Items)
            {
                if (string.Equals(item.Tag?.ToString(), roleToSelect, StringComparison.OrdinalIgnoreCase))
                {
                    cmbRole.SelectedItem = item;
                    return;
                }
            }

            if (cmbRole.Items.Count > 0)
            {
                cmbRole.SelectedIndex = 0;
            }
        }

        private void AnyFieldChanged(object sender, RoutedEventArgs e)
        {
            ValidateForm();
        }

        private void ValidateForm()
        {
            bool hasUsername = !string.IsNullOrWhiteSpace(txtUsername.Text);
            bool hasRole = cmbRole.SelectedItem is ComboBoxItem;
            bool hasPassword = !string.IsNullOrWhiteSpace(txtPassword.Password);
            bool passwordMatches = txtPassword.Password == txtConfirmPassword.Password;
            bool passwordValid = _isEditMode ? (!hasPassword || passwordMatches) : (hasPassword && passwordMatches);

            btnSave.IsEnabled = hasUsername && hasRole && passwordValid;
            txtError.Visibility = Visibility.Collapsed;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                ShowError(FindResource("UsernameRequired") as string);
                return;
            }

            if (cmbRole.SelectedItem is not ComboBoxItem selectedRole)
            {
                ShowError(FindResource("RoleRequired") as string);
                return;
            }

            bool hasPassword = !string.IsNullOrWhiteSpace(txtPassword.Password);
            if (!_isEditMode && !hasPassword)
            {
                ShowError(FindResource("PasswordRequired") as string);
                return;
            }

            if (txtPassword.Password != txtConfirmPassword.Password)
            {
                ShowError(FindResource("PasswordsDoNotMatch") as string);
                return;
            }

            ResultUser = new User
            {
                UserId = _sourceUser.UserId,
                Username = txtUsername.Text.Trim(),
                Role = selectedRole.Tag?.ToString(),
                PasswordHash = hasPassword ? HashPassword(txtPassword.Password) : null
            };

            DialogResult = true;
            Close();
        }

        private void ShowError(string? message)
        {
            txtError.Text = message ?? "Error";
            txtError.Visibility = Visibility.Visible;
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }
    }
}
