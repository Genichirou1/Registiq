using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class InventoryHistoryPage : Page
    {
        private readonly int _inventoryNumber;
        private readonly DatabaseService _databaseService;
        private List<InventoryHistory> allHistory = new List<InventoryHistory>();
        private List<InventoryHistory> filteredHistory = new List<InventoryHistory>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 15;

        public InventoryHistoryPage(int inventoryNumber)
        {
            InitializeComponent();
            _inventoryNumber = inventoryNumber;
            _databaseService = new DatabaseService();
            Loaded += InventoryHistoryPage_Loaded;
            DateChangeFilterPicker.SelectedDateChanged += FilterChanged;
            ActionFilterTextBox.TextChanged += FilterChanged;
            EmployerFilterTextBox.TextChanged += FilterChanged;
            NoteFilterTextBox.TextChanged += FilterChanged;
        }

        private async void InventoryHistoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        private async Task LoadHistoryAsync()
        {
            allHistory = await _databaseService.GetInventoryHistoryByInventoryNumberAsync(_inventoryNumber);
            ApplyFilter();
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            currentPage = 1;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var dateChange = DateChangeFilterPicker.SelectedDate;
            var action = ActionFilterTextBox.Text?.ToLower() ?? string.Empty;
            var employer = EmployerFilterTextBox.Text?.ToLower() ?? string.Empty;
            var note = NoteFilterTextBox.Text?.ToLower() ?? string.Empty;

            filteredHistory = allHistory
                .Where(item => (dateChange == null || (item.DateChange.HasValue && item.DateChange.Value.Date == dateChange.Value.Date))
                    && (string.IsNullOrEmpty(action) || (item.Action != null && item.Action.ToLower().Contains(action)))
                    && (string.IsNullOrEmpty(employer) || (item.Employer?.FullName != null && item.Employer.FullName.ToLower().Contains(employer)))
                    && (string.IsNullOrEmpty(note) || (item.Note != null && item.Note.ToLower().Contains(note))))
                .ToList();

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredHistory.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            var pageItems = filteredHistory
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            HistoryListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = $"{currentPage} / {totalPages}";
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
            mainWindow?.NavigateToPage(new InventoryPage());
        }
    }
} 