using iNKORE.UI.WPF.Modern.Controls;
using iNKORE.UI.WPF.Modern.Media.Animation;
using Registiq.Dialogs;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class SupplyPage : Page
    {
        private List<Supply> allSupplies = new List<Supply>();
        private List<Supply> filteredSupplies = new List<Supply>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 13;
        private readonly DatabaseService _databaseService;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public SupplyPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += SupplyPage_Loaded;
            SizeChanged += SupplyPage_SizeChanged;
            SupplyListView.SizeChanged += SupplyListView_SizeChanged;
            TitleFilterTextBox.TextChanged += FilterChanged;
            CategoryFilterTextBox.TextChanged += FilterChanged;
            AmountSlider.ValueChanged += FilterChanged;
            DateFilterPicker.SelectedDateChanged += FilterChanged;
        }

        private async void SupplyPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
            RecalculatePageSize();
        }

        private void SupplyPage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private void SupplyListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                allSupplies = await _databaseService.GetAllSuppliesAsync();

                if (allSupplies.Any())
                {
                    double maxAmount = allSupplies.Where(s => s.Amount.HasValue).Select(s => s.Amount.Value).DefaultIfEmpty(1000).Max();
                    AmountSlider.Maximum = maxAmount;
                    AmountSlider.Value = maxAmount;
                }

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("LoadError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            currentPage = 1;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (!IsLoaded) return;
            var title = TitleFilterTextBox.Text?.ToLower() ?? string.Empty;
            var category = CategoryFilterTextBox.Text?.ToLower() ?? string.Empty;
            var maxAmount = AmountSlider.Value;
            var selectedDate = DateFilterPicker.SelectedDate;

            filteredSupplies = allSupplies
                .Where(item => (string.IsNullOrEmpty(title) || (item.Title != null && item.Title.ToLower().Contains(title)))
                    && (string.IsNullOrEmpty(category) || (item.Category?.Name != null && item.Category.Name.ToLower().Contains(category)))
                    && (item.Amount.HasValue && item.Amount.Value <= maxAmount)
                    && (selectedDate == null || (item.DateLastReceipt.HasValue && item.DateLastReceipt.Value.Date == selectedDate.Value.Date)))
                .ToList();

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredSupplies.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            if (!IsLoaded) return;
            var pageItems = filteredSupplies
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            SupplyListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = string.Format(GetString("PageNumber"), currentPage, totalPages);
        }

        private void RecalculatePageSize()
        {
            double rowHeight = 45.0;
            double availableHeight = SupplyListView.ActualHeight;

            if (availableHeight <= 0)
                return;

            int newPageSize = (int)(availableHeight / rowHeight);
            if (newPageSize < 1) newPageSize = 1;

            if (newPageSize != pageSize)
            {
                pageSize = newPageSize;
                ApplyFilter();
            }
        }

        private void PreviousPage_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                DisplayPage();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                DisplayPage();
            }
        }

        private async void deleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedSupply = SupplyListView.SelectedItem as Supply;
            if (selectedSupply == null)
            {
                SnackbarService.ShowInfo(GetString("ConsumableSelectToDelete"), GetString("Information"));
                return;
            }

            var result = MessageBox.Show(string.Format(GetString("ConsumableDeleteConfirm"), selectedSupply.Title),
                                         GetString("Confirm"),
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = await _databaseService.DeleteSupplyAsync(selectedSupply.SuppliesId);
                    if (success)
                    {
                        SnackbarService.ShowSuccess(GetString("ConsumableDeleted"), GetString("Success"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        var relatedCancellations = await _databaseService.GetAllCancellationsAsync();
                        var hasRelatedCancellations = relatedCancellations.Any(c => c.SuppliesId == selectedSupply.SuppliesId);
                        
                        if (hasRelatedCancellations)
                        {
                            MessageBox.Show(GetString("ConsumableCannotDeleteWithCancellations"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else
                        {
                            MessageBox.Show(GetString("ConsumableNotFound"));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("DeleteError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void editButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedSupply = SupplyListView.SelectedItem as Supply;
            if (selectedSupply == null)
            {
                SnackbarService.ShowInfo(GetString("ConsumableSelectToEdit"), GetString("Information"));
                return;
            }

            var dialog = new SupplyDialog(selectedSupply);
            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                try
                {
                    bool success = await _databaseService.UpdateSupplyAsync(selectedSupply);
                    if (success)
                    {
                        SnackbarService.ShowSuccess(GetString("ConsumableUpdated"), GetString("Success"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        SnackbarService.ShowWarning(GetString("UpdateError"), GetString("Error"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("UpdateError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void addButton_Click(object sender, RoutedEventArgs e)
        {
            var newSupply = new Supply();
            var dialog = new SupplyDialog(newSupply);
            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                try
                {
                    bool success = await _databaseService.AddSupplyAsync(newSupply);
                    if (success)
                    {
                        SnackbarService.ShowSuccess(GetString("ConsumableAdded"), GetString("Success"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        SnackbarService.ShowWarning(GetString("AddError"), GetString("Error"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("AddError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
} 
