using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace Registiq.Dialogs
{
    public partial class EditRepairDialog : ContentDialog
    {
        private readonly DatabaseService _databaseService;
        private Repair originalRepair;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public EditRepairDialog(Repair repair)
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            originalRepair = repair;
            
            var repairCopy = new Repair
            {
                RequestId = repair.RequestId,
                InventoryNumber = repair.InventoryNumber,
                DateRequest = repair.DateRequest,
                Status = repair.Status,
                Note = repair.Note
            };
            
            this.DataContext = repairCopy;
            
            Loaded += EditRepairDialog_Loaded;
            this.PrimaryButtonClick += EditRepairDialog_PrimaryButtonClick;
        }

        public Repair UpdatedRepair { get; private set; }

        private void EditRepairDialog_Loaded(object sender, RoutedEventArgs e)
        {
            var repair = this.DataContext as Repair;
            if (repair != null)
            {
                RequestIdTextBox.Text = repair.RequestId.ToString();
                InventoryNumberTextBox.Text = repair.InventoryNumber?.ToString() ?? "";
                
                switch (repair.Status)
                {
                    case "Pending":
                    case "Ожидает":
                        StatusComboBox.SelectedIndex = 0;
                        break;
                    case "In Progress":
                    case "В работе":
                        StatusComboBox.SelectedIndex = 1;
                        break;
                    case "Completed":
                    case "Завершен":
                        StatusComboBox.SelectedIndex = 2;
                        break;
                    case "Cancelled":
                    case "Отменен":
                        StatusComboBox.SelectedIndex = 3;
                        break;
                    default:
                        StatusComboBox.SelectedIndex = 0;
                        break;
                }
            }
        }

        private void StatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var repair = this.DataContext as Repair;
            if (repair != null && StatusComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                repair.Status = selectedItem.Content.ToString();
            }
        }

        private async void EditRepairDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;

            var repair = this.DataContext as Repair;
            if (repair == null)
            {
                MessageBox.Show(GetString("InvalidData"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Валидация
            if (repair.DateRequest == null)
            {
                MessageBox.Show(GetString("EnterRequestDate"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(repair.Status))
            {
                MessageBox.Show(GetString("EnterRepairStatus"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Обновляем оригинальный объект
                originalRepair.DateRequest = repair.DateRequest;
                originalRepair.Status = repair.Status;
                originalRepair.Note = repair.Note;

                bool success = await _databaseService.UpdateRepairAsync(originalRepair);
                if (success)
                {
                    // Обновляем статус оборудования в зависимости от статуса ремонта
                    if (originalRepair.InventoryNumber.HasValue)
                    {
                        var inventory = await _databaseService.GetInventoryByNumberAsync(originalRepair.InventoryNumber.Value);
                        if (inventory != null)
                        {
                            string newStatus = "";
                            switch (originalRepair.Status)
                            {
                                case "Completed":
                                case "Завершен":
                                    newStatus = GetString("Working");
                                    break;
                                case "Cancelled":
                                case "Отменен":
                                    newStatus = GetString("Working");
                                    break;
                                case "In Progress":
                                case "В работе":
                                    newStatus = GetString("InRepair");
                                    break;
                                case "Pending":
                                case "Ожидает":
                                    newStatus = GetString("InRepair");
                                    break;
                            }

                            if (!string.IsNullOrEmpty(newStatus) && inventory.Status != newStatus)
                            {
                                inventory.Status = newStatus;
                                await _databaseService.UpdateInventoryAsync(inventory);
                            }
                        }
                    }

                    // Сохраняем обновленный ремонт для передачи обратно
                    UpdatedRepair = originalRepair;
                    
                    MessageBox.Show(GetString("RepairUpdated"), GetString("Success"), MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Hide();
                }
                else
                {
                    MessageBox.Show(GetString("RepairNotFound"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("UpdateError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 