using iNKORE.UI.WPF.Modern.Controls;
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
    public partial class SuppliesPage : Page
    {
        private List<EquipmentReceipt> allReceipts = new List<EquipmentReceipt>();
        private List<EquipmentReceipt> filteredReceipts = new List<EquipmentReceipt>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 13;
        private readonly DatabaseService _databaseService;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public SuppliesPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += SuppliesPage_Loaded;
            SizeChanged += SuppliesPage_SizeChanged;
            EquipmentListView.SizeChanged += EquipmentListView_SizeChanged;
            TitleFilterTextBox.TextChanged += FilterChanged;
            AmountSlider.ValueChanged += FilterChanged;
            PriceSlider.ValueChanged += FilterChanged;
            SupplierFilterTextBox.TextChanged += FilterChanged;
            DateReceiptFilterPicker.SelectedDateChanged += FilterChanged;
            NoteFilterTextBox.TextChanged += FilterChanged;
        }

        private async void SuppliesPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
            RecalculatePageSize();
        }

        private void SuppliesPage_SizeChanged(object sender, SizeChangedEventArgs e)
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
                allReceipts = await _databaseService.GetAllEquipmentReceiptsAsync();
                
                if (PriceSlider == null || AmountSlider == null)
                    return;

                if (allReceipts.Any())
                {
                    var amountsWithValues = allReceipts.Where(r => r.Amount.HasValue).Select(r => r.Amount.Value);
                    double maxAmount = amountsWithValues.Any() ? amountsWithValues.Max() : 1000;
                    AmountSlider.Maximum = maxAmount;
                    AmountSlider.Value = maxAmount;

                    var pricesWithValues = allReceipts.Where(r => r.Price.HasValue).Select(r => r.Price.Value);
                    double maxPrice = pricesWithValues.Any() ? pricesWithValues.Max() : 100000;
                    PriceSlider.Maximum = maxPrice;
                    PriceSlider.Value = maxPrice;
                }
                else
                {
                    AmountSlider.Maximum = 1000;
                    AmountSlider.Value = 1000;
                    PriceSlider.Maximum = 100000;
                    PriceSlider.Value = 100000;
                }
                
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            currentPage = 1;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (TitleFilterTextBox == null || AmountSlider == null || PriceSlider == null || 
                SupplierFilterTextBox == null || DateReceiptFilterPicker == null || NoteFilterTextBox == null)
                return;

            var title = TitleFilterTextBox.Text?.ToLower() ?? string.Empty;
            var maxAmount = AmountSlider.Value;
            var maxPrice = PriceSlider.Value;
            var supplier = SupplierFilterTextBox.Text?.ToLower() ?? string.Empty;
            DateTime? dateReceipt = DateReceiptFilterPicker.SelectedDate;
            var note = NoteFilterTextBox.Text?.ToLower() ?? string.Empty;

            filteredReceipts = allReceipts
                .Where(item =>
                    (string.IsNullOrEmpty(title) || (item.Item != null && item.Item.Title != null && item.Item.Title.ToLower().Contains(title)))
                    && (!item.Amount.HasValue || item.Amount.Value <= maxAmount)
                    && (!item.Price.HasValue || item.Price.Value <= maxPrice)
                    && (string.IsNullOrEmpty(supplier) || (item.Supplier != null && item.Supplier.ToLower().Contains(supplier)))
                    && (dateReceipt == null || (item.DateReceipt.HasValue && item.DateReceipt.Value.Date == dateReceipt.Value.Date))
                    && (string.IsNullOrEmpty(note) || (item.Note != null && item.Note.ToLower().Contains(note)))
                )
                .ToList();

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredReceipts.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            if (EquipmentListView == null || PageNumberTextBlock == null)
                return;

            if (filteredReceipts == null)
            {
                EquipmentListView.ItemsSource = null;
                PageNumberTextBlock.Text = "0 / 0";
                return;
            }

            var pageItems = filteredReceipts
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

        private void backButton_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Application.Current.MainWindow as MainWindow;
            mainWindow?.NavigateToPage(new EquipmentPage());
        }
    }
}
