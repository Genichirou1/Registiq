using System.Windows.Controls;
using Registiq.Services;
using System.Threading.Tasks;
using System.Windows;
using Registiq.Entities;
using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Localization;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace Registiq.Dialogs
{
    public partial class EquipmentDialog : ContentDialog
    {
        private readonly DatabaseService _databaseService;
        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }
        public EquipmentDialog()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            PopulateAccountingChoices();
            Loaded += EquipmentDialog_Loaded;
        }
        private void PopulateAccountingChoices()
        {
            var groups = new System.Collections.Generic.List<object> { null };
            for (int i = 1; i <= 10; i++)
            {
                groups.Add(i);
            }
            DepreciationGroupComboBox.ItemsSource = groups;

            AssetTypeComboBox.ItemsSource = new[]
            {
                GetString("AssetType_Movable"),
                GetString("AssetType_Immovable"),
                GetString("AssetType_ValuableMovable")
            };
        }
        private async void EquipmentDialog_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
        }

        private async Task LoadCategoriesAsync()
        {
            try
            {
                var categories = await _databaseService.GetAllEquipmentCategoriesAsync();
                CategoryComboBox.ItemsSource = categories;
            }
            catch
            {

            }
        }

        private void AddCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            AddCategoryPanel.Visibility = AddCategoryPanel.Visibility == Visibility.Visible 
                ? Visibility.Collapsed 
                : Visibility.Visible;
        }

        private async void ConfirmAddCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            var categoryName = NewCategoryNameTextBox.Text;
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                MessageBox.Show((string)Application.Current.FindResource("EnterCategoryName"), (string)Application.Current.FindResource("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var newCategory = new EquipmentCategory { Name = categoryName };

            var success = await _databaseService.AddEquipmentCategoryAsync(newCategory);
            if (success)
            {
                NewCategoryNameTextBox.Clear();
                AddCategoryPanel.Visibility = Visibility.Collapsed;
                await LoadCategoriesAsync();

                CategoryComboBox.SelectedValue = newCategory.CategoryId;
            }
            else
            {
                MessageBox.Show((string)Application.Current.FindResource("CategoryAddError"), (string)Application.Current.FindResource("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public string Supplier
        {
            get => SupplierTextBox.Text;
            set => SupplierTextBox.Text = value;
        }
        public string Note
        {
            get => NoteTextBox.Text;
            set => NoteTextBox.Text = value;
        }

        public bool ValidateFields()
        {
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
            {
                MessageBox.Show(GetString("EnterEquipmentName"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleTextBox.Focus();
                return false;
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                MessageBox.Show(GetString("SelectEquipment"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                CategoryComboBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(AmountTextBox.Text) || !int.TryParse(AmountTextBox.Text, out int amount) || amount <= 0)
            {
                MessageBox.Show(GetString("EnterAmount"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                AmountTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(PriceTextBox.Text) || !double.TryParse(PriceTextBox.Text, out double price) || price <= 0)
            {
                MessageBox.Show(GetString("EnterPrice"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                PriceTextBox.Focus();
                return false;
            }

            if (DatePicker.SelectedDate == null)
            {
                MessageBox.Show(GetString("EnterName"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                DatePicker.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(SupplierTextBox.Text))
            {
                MessageBox.Show(GetString("EnterSupplier"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                SupplierTextBox.Focus();
                return false;
            }

            return true;
        }
    }
} 