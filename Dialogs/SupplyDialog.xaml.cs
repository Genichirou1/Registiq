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
    public partial class SupplyDialog : ContentDialog
    {
        private readonly DatabaseService _databaseService;
        private readonly Supply _supply;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public SupplyDialog(Supply supply)
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            _supply = supply;
            DataContext = _supply;
            Loaded += SupplyDialog_Loaded;
        }

        private async void SupplyDialog_Loaded(object sender, RoutedEventArgs e)
        {
            if (_supply.DateLastReceipt == null)
            {
                datePicker.SelectedDate = DateTime.Now;
            }
            await LoadCategoriesAsync();
        }

        private async Task LoadCategoriesAsync()
        {
            try
            {
                var categories = await _databaseService.GetAllSuppliesCategoriesAsync();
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
                MessageBox.Show(GetString("EnterCategoryName"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var newCategory = new SuppliesCategory { Name = categoryName };

            var success = await _databaseService.AddSuppliesCategoryAsync(newCategory);
            if (success)
            {
                MessageBox.Show(GetString("CategoryAdded"), GetString("Success"), MessageBoxButton.OK, MessageBoxImage.Information);
                NewCategoryNameTextBox.Clear();
                AddCategoryPanel.Visibility = Visibility.Collapsed;
                await LoadCategoriesAsync();

                CategoryComboBox.SelectedValue = newCategory.CategoryId;
            }
            else
            {
                MessageBox.Show(GetString("CategoryAddError"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}   
