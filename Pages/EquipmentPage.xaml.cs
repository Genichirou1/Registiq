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
    public partial class EquipmentPage : Page
    {
        private List<Equipment> allEquipment = new List<Equipment>();
        private List<Equipment> filteredEquipment = new List<Equipment>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 13;
        private readonly DatabaseService _databaseService;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public EquipmentPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += EquipmentPage_Loaded;
            SizeChanged += EquipmentPage_SizeChanged;
            EquipmentListView.SizeChanged += EquipmentListView_SizeChanged;
            TitleFilterTextBox.TextChanged += FilterChanged;
            CategoryFilterComboBox.SelectionChanged += FilterChanged;
            AmountSlider.ValueChanged += FilterChanged;
            PriceSlider.ValueChanged += FilterChanged;
            DateFilterPicker.SelectedDateChanged += FilterChanged;
        }

        private async void EquipmentPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
            RecalculatePageSize();
        }

        private void EquipmentPage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private void EquipmentListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                allEquipment = await _databaseService.GetAllEquipmentAsync();
                var categories = await _databaseService.GetAllEquipmentCategoriesAsync();
                CategoryFilterComboBox.ItemsSource = categories;

                if (allEquipment.Any())
                {
                    double maxAmount = allEquipment.Where(e => e.Amount.HasValue).Select(e => e.Amount.Value).DefaultIfEmpty(1000).Max();
                    AmountSlider.Maximum = maxAmount;
                    AmountSlider.Value = maxAmount;

                    double maxPrice = allEquipment.Where(e => e.Price.HasValue).Select(e => e.Price.Value).DefaultIfEmpty(100000).Max();
                    PriceSlider.Maximum = maxPrice;
                    PriceSlider.Value = maxPrice;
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
            var selectedCategory = CategoryFilterComboBox.SelectedItem as EquipmentCategory;
            var maxAmount = AmountSlider.Value;
            var maxPrice = PriceSlider.Value;
            var selectedDate = DateFilterPicker.SelectedDate;

            filteredEquipment = allEquipment
                .Where(item => (string.IsNullOrEmpty(title) || (item.Title != null && item.Title.ToLower().Contains(title)))
                    && (selectedCategory == null || (item.CategoryId == selectedCategory.CategoryId))
                    && (!item.Amount.HasValue || item.Amount.Value <= maxAmount)
                    && (item.Price.HasValue && item.Price.Value <= maxPrice)
                    && (selectedDate == null || (item.DateLastReceipt.HasValue && item.DateLastReceipt.Value.Date == selectedDate.Value.Date)))
                .ToList();

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredEquipment.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            if (!IsLoaded) return;
            var pageItems = filteredEquipment
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            EquipmentListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = string.Format(GetString("PageNumber"), currentPage, totalPages);
        }

        private void RecalculatePageSize()
        {
            double rowHeight = 45.0;
            double availableHeight = EquipmentListView.ActualHeight;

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
            var selectedEquipment = EquipmentListView.SelectedItem as Equipment;
            if (selectedEquipment == null)
            {
                MessageBox.Show(GetString("SelectEquipmentToDelete"));
                return;
            }

            var result = MessageBox.Show(string.Format(GetString("DeleteEquipmentConfirm"), selectedEquipment.Title),
                                         GetString("Confirm"),
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = await _databaseService.DeleteEquipmentAsync(selectedEquipment.ItemId);
                    if (success)
                    {
                        MessageBox.Show(GetString("EquipmentDeleted"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        var relatedInventories = await _databaseService.GetAllInventoryAsync();
                        var hasRelatedInventories = relatedInventories.Any(i => i.ItemId == selectedEquipment.ItemId);
                        
                        if (hasRelatedInventories)
                        {
                            MessageBox.Show(GetString("CannotDeleteEquipmentWithInventory"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else
                        {
                            MessageBox.Show(GetString("EquipmentNotFound"));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("DeleteError"), ex.Message));
                }
            }
        }

        private async void editButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedEquipment = EquipmentListView.SelectedItem as Equipment;
            if (selectedEquipment == null)
            {
                MessageBox.Show(GetString("SelectEquipmentToEdit"));
                return;
            }

            var lastReceipt = await _databaseService.GetLastReceiptForEquipmentAsync(selectedEquipment.ItemId);

            var dialog = new EquipmentDialog
            {
                Title = GetString("EditEquipment"),
                PrimaryButtonText = GetString("Save"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary,
                DataContext = new Equipment
                {
                    ItemId = selectedEquipment.ItemId,
                    Title = selectedEquipment.Title,
                    Amount = selectedEquipment.Amount,
                    Price = selectedEquipment.Price,
                    DateLastReceipt = selectedEquipment.DateLastReceipt,
                    CategoryId = selectedEquipment.CategoryId
                }
            };

            if (lastReceipt != null)
            {
                dialog.Supplier = lastReceipt.Supplier;
                dialog.Note = lastReceipt.Note;
            }

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                if (!dialog.ValidateFields())
                {
                    return;
                }

                try
                {
                    var updatedEquipment = dialog.DataContext as Equipment;
                    bool success = await _databaseService.UpdateEquipmentAsync(updatedEquipment);
                    if (success)
                    {
                        var receipt = new EquipmentReceipt
                        {
                            ItemId = updatedEquipment.ItemId,
                            Amount = updatedEquipment.Amount,
                            Price = updatedEquipment.Price,
                            DateReceipt = updatedEquipment.DateLastReceipt,
                            Supplier = string.IsNullOrWhiteSpace(dialog.Supplier) ? GetString("DefaultSupplier") : dialog.Supplier,
                            Note = string.IsNullOrWhiteSpace(dialog.Note) ? GetString("EquipmentUpdateNote") : dialog.Note
                        };

                        await _databaseService.AddEquipmentReceiptAsync(receipt);
                        MessageBox.Show(GetString("EquipmentUpdated"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        MessageBox.Show(GetString("UpdateError"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"{GetString("Error")}: {ex.Message}");
                }
            }
        }

        private async void addButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new EquipmentDialog
            {
                Title = GetString("AddEquipment"),
                PrimaryButtonText = GetString("Add"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary,
                DataContext = new Equipment
                {
                    DateLastReceipt = DateTime.Now
                }
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                if (!dialog.ValidateFields())
                {
                    return;
                }

                try
                {
                    var newEquipment = dialog.DataContext as Equipment;
                    
                    var existingEquipment = await _databaseService.GetEquipmentByTitleAsync(newEquipment.Title);
                    bool isNewEquipment = existingEquipment == null;
                    
                    var equipmentId = await _databaseService.AddOrUpdateEquipmentAsync(newEquipment);
                    if (equipmentId.HasValue)
                    {
                        var receipt = new EquipmentReceipt
                        {
                            ItemId = equipmentId.Value,
                            Amount = newEquipment.Amount,
                            Price = newEquipment.Price,
                            DateReceipt = newEquipment.DateLastReceipt,
                            Supplier = string.IsNullOrWhiteSpace(dialog.Supplier) ? GetString("DefaultSupplier") : dialog.Supplier,
                            Note = string.IsNullOrWhiteSpace(dialog.Note) ? GetString("EquipmentSupplyNote") : dialog.Note
                        };

                        await _databaseService.AddEquipmentReceiptAsync(receipt);
                        
                        if (isNewEquipment)
                        {
                            MessageBox.Show(GetString("EquipmentAdded"));
                        }
                        else
                        {
                            MessageBox.Show(GetString("EquipmentUpdated"));
                        }
                        
                        await LoadDataAsync();
                    }
                    else
                    {
                        MessageBox.Show(GetString("AddError"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"{GetString("Error")}: {ex.Message}");
                }
            }
        }

        private void suppliesButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow mainWindow = Application.Current.MainWindow as MainWindow;
            mainWindow.NavigateToPage(new SuppliesPage());
        }
    }
}
