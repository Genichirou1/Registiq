using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Dialogs;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    /// <summary>
    /// Логика взаимодействия для RepairPage.xaml
    /// </summary>
    public partial class RepairPage : Page
    {
        private ObservableCollection<Repair> allRepairs = new ObservableCollection<Repair>();
        private ObservableCollection<Repair> filteredRepairs = new ObservableCollection<Repair>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 13;
        private readonly DatabaseService _databaseService;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public RepairPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += RepairPage_Loaded;
            SizeChanged += RepairPage_SizeChanged;
            RepairListView.SizeChanged += RepairListView_SizeChanged;
            InventoryNumberFilterTextBox.TextChanged += FilterChanged;
            StatusFilterComboBox.SelectionChanged += FilterChanged;
            DateRequestFilterPicker.SelectedDateChanged += FilterChanged;
            NoteFilterTextBox.TextChanged += FilterChanged;
        }

        private async void RepairPage_Loaded(object sender, RoutedEventArgs e)
        {
            editButton.IsEnabled = UserRoleHelper.CanModifyAssets(UserSession.CurrentUser);
            await LoadDataAsync();
            RecalculatePageSize();
        }

        private void RepairPage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private void RepairListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                var repairsList = await _databaseService.GetAllRepairsAsync();
                allRepairs.Clear();
                if (repairsList != null)
                {
                    foreach (var repair in repairsList)
                    {
                        allRepairs.Add(repair);
                    }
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
            var inventoryNumber = InventoryNumberFilterTextBox.Text?.ToLower() ?? string.Empty;
            var status = (StatusFilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? GetString("All");
            var selectedDate = DateRequestFilterPicker.SelectedDate;
            var note = NoteFilterTextBox.Text?.ToLower() ?? string.Empty;

            var filteredList = allRepairs
                .Where(item => (string.IsNullOrEmpty(inventoryNumber) || (item.InventoryNumber.HasValue && item.InventoryNumber.Value.ToString().Contains(inventoryNumber)))
                    && (status == GetString("All") || (item.Status != null && item.Status == status))
                    && (selectedDate == null || (item.DateRequest.HasValue && item.DateRequest.Value.Date == selectedDate.Value.Date))
                    && (string.IsNullOrEmpty(note) || (item.Note != null && item.Note.ToLower().Contains(note))))
                .ToList();

            filteredRepairs.Clear();
            foreach (var repair in filteredList)
            {
                filteredRepairs.Add(repair);
            }

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredRepairs.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            if (!IsLoaded) return;
            var pageItems = filteredRepairs
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            RepairListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = string.Format(GetString("PageNumber"), currentPage, totalPages);
        }

        private void RecalculatePageSize()
        {
            double rowHeight = 45.0;
            double availableHeight = RepairListView.ActualHeight;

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

        private async void editButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedRepair = RepairListView.SelectedItem as Repair;
            if (selectedRepair == null)
            {
                MessageBox.Show(GetString("SelectRepairToEdit"));
                return;
            }

            var dialog = new EditRepairDialog(selectedRepair);
            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                // Используем обновленный ремонт из диалога
                if (dialog.UpdatedRepair != null)
                {
                    // Обновляем элемент в коллекции
                    var existingItem = allRepairs.FirstOrDefault(r => r.RequestId == dialog.UpdatedRepair.RequestId);
                    if (existingItem != null)
                    {
                        var index = allRepairs.IndexOf(existingItem);
                        allRepairs[index] = dialog.UpdatedRepair;
                    }
                    
                    // Обновляем фильтрованную коллекцию
                    ApplyFilter();
                    
                    // Выбираем обновленный элемент
                    var updatedRepair = allRepairs.FirstOrDefault(r => r.RequestId == dialog.UpdatedRepair.RequestId);
                    if (updatedRepair != null)
                    {
                        RepairListView.SelectedItem = updatedRepair;
                    }
                }
                else
                {
                    // Fallback: перезагружаем все данные
                    await LoadDataAsync();
                }
                
                // Принудительно обновляем отображение
                RepairListView.Items.Refresh();
            }
        }

        private void RefreshRepairItem(Repair repair)
        {
            var existingItem = allRepairs.FirstOrDefault(r => r.RequestId == repair.RequestId);
            if (existingItem != null)
            {
                var index = allRepairs.IndexOf(existingItem);
                allRepairs[index] = repair;
            }
        }
    }
} 
