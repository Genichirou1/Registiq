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

namespace Registiq.Dialogs
{
    public partial class AddRepairDialog : ContentDialog
    {
        private readonly DatabaseService _databaseService;
        private List<Inventory> availableInventory;
        private Inventory selectedInventory;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public AddRepairDialog()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            
            var repair = new Repair { DateRequest = DateTime.Now };
            this.DataContext = repair;
            
            Loaded += AddRepairDialog_Loaded;
            this.PrimaryButtonClick += AddRepairDialog_PrimaryButtonClick;
        }

        public AddRepairDialog(Inventory inventory)
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            selectedInventory = inventory;
            
            var repair = new Repair 
            { 
                DateRequest = DateTime.Now,
                InventoryNumber = inventory.InventoryNumber,
                Status = GetString("StatusPending"),
                Note = string.Format(GetString("AutoRepairCreated"), inventory.InventoryNumber)
            };
            this.DataContext = repair;
            
            Loaded += AddRepairDialog_Loaded;
            this.PrimaryButtonClick += AddRepairDialog_PrimaryButtonClick;
        }

        public Inventory UpdatedInventory { get; private set; }

        private async void AddRepairDialog_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadInitialData();
            RequestDatePicker.SelectedDate = DateTime.Now;
        }

        private void InventoryNumberComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var repair = this.DataContext as Repair;
            if (repair != null && InventoryNumberComboBox.SelectedValue != null)
            {
                repair.InventoryNumber = (int)InventoryNumberComboBox.SelectedValue;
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

        private async Task LoadInitialData()
        {
            try
            {
                if (selectedInventory != null)
                {
                    availableInventory = new List<Inventory> { selectedInventory };
                    InventoryNumberComboBox.ItemsSource = availableInventory;
                    InventoryNumberComboBox.SelectedItem = selectedInventory;
                    InventoryNumberComboBox.IsEnabled = false;
                }
                else
                {
                    availableInventory = await _databaseService.GetAllInventoryAsync();
                    availableInventory = availableInventory.Where(i => i.Status != GetString("InRepair")).ToList();
                    
                    InventoryNumberComboBox.ItemsSource = availableInventory;
                }
                
                StatusComboBox.SelectedIndex = 0; 
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("LoadError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void AddRepairDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;

            var repair = this.DataContext as Repair;
            if (repair == null)
            {
                MessageBox.Show(GetString("InvalidData"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (repair.InventoryNumber == null)
            {
                MessageBox.Show(GetString("SelectInventoryForRepair"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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
                bool success = await _databaseService.AddRepairAsync(repair);
                if (success)
                {
                    var inventory = selectedInventory ?? availableInventory.FirstOrDefault(i => i.InventoryNumber == repair.InventoryNumber);
                    if (inventory != null)
                    {
                        inventory.Status = GetString("InRepair");
                        bool updateSuccess = await _databaseService.UpdateInventoryAsync(inventory);
                        if (!updateSuccess)
                        {
                            MessageBox.Show(GetString("RepairRegistrationError"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        
                        // Сохраняем обновленный инвентарь для передачи обратно
                        UpdatedInventory = inventory;
                    }

                    MessageBox.Show(GetString("RepairAdded"), GetString("Success"), MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Hide();
                }
                else
                {
                    MessageBox.Show(GetString("RepairRegistrationError"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("RepairRegistrationError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 