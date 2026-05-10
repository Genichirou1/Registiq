using iNKORE.UI.WPF.Modern.Controls;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using Registiq.Dialogs;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class InventoryPage : Page
    {
        private ObservableCollection<Inventory> allInventoryItems = new ObservableCollection<Inventory>();
        private ObservableCollection<Inventory> filteredInventoryItems = new ObservableCollection<Inventory>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 10;
        private readonly DatabaseService _databaseService;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public InventoryPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += InventoryPage_Loaded;
            SizeChanged += InventoryPage_SizeChanged;
            TitleFilterTextBox.TextChanged += FilterChanged;
            StatusFilterComboBox.SelectionChanged += FilterChanged;
            EmployerFilterTextBox.TextChanged += FilterChanged;
            DateDebitingFilterPicker.SelectedDateChanged += FilterChanged;
            NoteFilterTextBox.TextChanged += FilterChanged;
        }

        private async void InventoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyPermissions();
            await LoadInventoryDataAsync();
            RecalculatePageSize();
        }

        private void ApplyPermissions()
        {
            bool canModifyAssets = UserRoleHelper.CanModifyAssets(UserSession.CurrentUser);
            IssueButton.IsEnabled = canModifyAssets;
            DisposeButton.IsEnabled = canModifyAssets;
            RegisterRepairButton.IsEnabled = canModifyAssets;
        }

        private void InventoryPage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private async Task LoadInventoryDataAsync()
        {
            try
            {
                var inventoryList = await _databaseService.GetAllInventoryAsync();
                allInventoryItems.Clear();
                if (inventoryList != null)
                {
                    foreach (var item in inventoryList)
                    {
                        allInventoryItems.Add(item);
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
            if (allInventoryItems == null)
            {
                allInventoryItems = new ObservableCollection<Inventory>();
            }

            string title = TitleFilterTextBox?.Text?.Trim().ToLower() ?? "";
            string status = (StatusFilterComboBox?.SelectedItem as ComboBoxItem)?.Content?.ToString()?.ToLower() ?? "";
            string employer = EmployerFilterTextBox?.Text?.Trim().ToLower() ?? "";
            DateTime? dateDebiting = DateDebitingFilterPicker?.SelectedDate;
            string note = NoteFilterTextBox?.Text?.Trim().ToLower() ?? "";

            string all = GetString("All").ToLower();

            var filteredList = allInventoryItems.Where(i =>
                (string.IsNullOrEmpty(title) || (i.Item?.Title != null && i.Item.Title.ToLower().Contains(title))) &&
                (string.IsNullOrEmpty(status) || status == all || (i.Status?.ToLower() == status)) &&
                (string.IsNullOrEmpty(employer) || (i.Employer?.FullName != null && i.Employer.FullName.ToLower().Contains(employer))) &&
                (dateDebiting == null || (i.DateDebiting.HasValue && i.DateDebiting.Value.Date == dateDebiting.Value.Date)) &&
                (string.IsNullOrEmpty(note) || (i.Note != null && i.Note.ToLower().Contains(note)))
            ).ToList();

            filteredInventoryItems.Clear();
            foreach (var item in filteredList)
            {
                filteredInventoryItems.Add(item);
            }

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredInventoryItems.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            var pageItems = filteredInventoryItems
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            EquipmentListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = $"{currentPage} / {totalPages}";
        }

        private void RecalculatePageSize()
        {
            if (EquipmentListView.ActualHeight > 0)
            {
                var itemHeight = 50; 
                int newPageSize = Math.Max(1, (int)(EquipmentListView.ActualHeight / itemHeight));
                if (newPageSize != pageSize)
                {
                    pageSize = newPageSize;
                    totalPages = Math.Max(1, (int)Math.Ceiling(filteredInventoryItems.Count / (double)pageSize));
                    if (currentPage > totalPages) currentPage = totalPages;
                    if (currentPage < 1) currentPage = 1;
                    DisplayPage();
                }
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

        private async void disposeButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedInventory = EquipmentListView.SelectedItem as Inventory;
            if (selectedInventory == null)
                return;

            var result = MessageBox.Show(
                string.Format(GetString("DisposeConfirm"), selectedInventory.Item?.Title ?? GetString("EquipmentName")),
                GetString("Confirm"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            var dialog = new DisposeEquipmentDialog
            {
                Title = GetString("DisposeEquipment"),
                PrimaryButtonText = GetString("Save"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var dialogResult = await dialog.ShowAsync();
            if (dialogResult != ContentDialogResult.Primary || !dialog.ValidateFields())
            {
                return;
            }

            try
            {
                selectedInventory.Status = GetString("Disposed");
                selectedInventory.DateDebiting = dialog.DisposalDate;
                selectedInventory.DisposalReason = dialog.DisposalReason;
                selectedInventory.Note = string.IsNullOrWhiteSpace(dialog.Note)
                    ? dialog.DisposalReason
                    : dialog.Note;

                bool success = await _databaseService.UpdateInventoryAsync(selectedInventory);
                if (success)
                {
                    var equipment = selectedInventory.Item ?? await _databaseService.GetEquipmentByIdAsync(selectedInventory.ItemId ?? 0);
                    if (equipment != null)
                    {
                        equipment.CurrentDepartment = null;
                        equipment.CurrentResponsiblePerson = null;
                        await _databaseService.UpdateEquipmentAsync(equipment);
                    }

                    await _databaseService.AddInventoryHistoryAsync(new InventoryHistory
                    {
                        InventoryNumber = selectedInventory.InventoryNumber,
                        EmployerId = selectedInventory.EmployerId,
                        Action = GetString("Disposed"),
                        DateChange = DateTime.Now,
                        Note = $"{GetString("WrittenOffEquipment")}: {dialog.DisposalReason}"
                    });
                    await LoadInventoryDataAsync();
                    EquipmentListView.Items.Refresh();
                }
                else
                {
                    MessageBox.Show(GetString("SaveError"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    string.Format(GetString("SaveError"), ex.Message),
                    GetString("Error"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void issueButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new IssueEquipmentDialog
            {
                Title = GetString("IssueEquipment"),
                PrimaryButtonText = GetString("Issue"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                var newInventoryItem = dialog.DataContext as Inventory;
                if (newInventoryItem.ItemId == 0 || newInventoryItem.EmployerId == 0)
                {
                    SnackbarService.ShowWarning(GetString("FillAllFields"), GetString("Information"));
                    return;
                }

                try
                {
                    var equipment = await _databaseService.GetEquipmentByIdAsync(newInventoryItem.ItemId.Value);
                    var employer = await _databaseService.GetEmployerByIdAsync(newInventoryItem.EmployerId.Value);
                    if (equipment != null && equipment.Amount > 0)
                    {
                        equipment.Amount--;
                        await _databaseService.UpdateEquipmentAsync(equipment);

                        newInventoryItem.Status = GetString("Working");
                        await _databaseService.AddInventoryAsync(newInventoryItem);

                        await _databaseService.AddEquipmentMovementAsync(new EquipmentMovement
                        {
                            EquipmentId = equipment.ItemId,
                            MovementDate = newInventoryItem.DateDebiting ?? DateTime.Now,
                            DocumentName = GetString("IssueEquipment"),
                            DocumentNumber = newInventoryItem.InventoryNumber > 0
                                ? newInventoryItem.InventoryNumber.ToString()
                                : null,
                            Department = employer?.Post,
                            ResponsiblePerson = employer?.FullName
                        });

                        await _databaseService.AddInventoryHistoryAsync(new InventoryHistory
                        {
                            InventoryNumber = newInventoryItem.InventoryNumber,
                            EmployerId = newInventoryItem.EmployerId,
                            Action = GetString("Working"),
                            DateChange = DateTime.Now,
                            Note = GetString("IssuedEquipment")
                        });

                        SnackbarService.ShowSuccess(GetString("EquipmentIssued"), GetString("Success"));
                        await LoadInventoryDataAsync();
                        EquipmentListView.Items.Refresh();
                    }
                    else
                    {
                        SnackbarService.ShowWarning(GetString("EquipmentNotAvailable"), GetString("Information"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("IssueError"), ex.Message));
                }
            }
        }

        private async void registerRepairButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedInventory = EquipmentListView.SelectedItem as Inventory;
            if (selectedInventory == null)
            {
                SnackbarService.ShowInfo(GetString("SelectInventoryForRepair"), GetString("Information"));
                return;
            }

            var dialog = new AddRepairDialog(selectedInventory);
            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                // Просто обновляем статус выбранного элемента
                selectedInventory.Status = GetString("InRepair");
                
                // Принудительно обновляем отображение
                EquipmentListView.Items.Refresh();
                
                // Также обновляем данные из базы
                await LoadInventoryDataAsync();
            }
        }

        private void historyButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedInventory = EquipmentListView.SelectedItem as Inventory;
            if (selectedInventory == null)
            {
                SnackbarService.ShowInfo(GetString("SelectInventoryForHistory"), GetString("Information"));
                return;
            }
            var historyPage = new InventoryHistoryPage(selectedInventory.InventoryNumber);
            var mainWindow = Application.Current.MainWindow as MainWindow;
            mainWindow?.NavigateToPage(historyPage);
        }

        private void RefreshInventoryItem(Inventory inventory)
        {
            var existingItem = allInventoryItems.FirstOrDefault(i => i.InventoryNumber == inventory.InventoryNumber);
            if (existingItem != null)
            {
                var index = allInventoryItems.IndexOf(existingItem);
                allInventoryItems[index] = inventory;
            }
        }
    }
}
