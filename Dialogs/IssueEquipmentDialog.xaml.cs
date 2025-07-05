using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Registiq.Localization;

namespace Registiq.Dialogs
{
    public partial class IssueEquipmentDialog : ContentDialog
    {
        private readonly DatabaseService _databaseService;
        

        public IssueEquipmentDialog()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            this.DataContext = new Inventory();
            Loaded += IssueEquipmentDialog_Loaded;
            this.PrimaryButtonClick += IssueEquipmentDialog_PrimaryButtonClick;
            this.CloseButtonClick += IssueEquipmentDialog_CloseButtonClick;
        }

        private async void IssueEquipmentDialog_Loaded(object sender, RoutedEventArgs e)
        {
            var inventory = this.DataContext as Inventory;            
            await LoadInitialData();
            IssueDatePicker.SelectedDate = DateTime.Now;

        }

        private async Task LoadInitialData()
        {
            var equipment = await _databaseService.GetAllEquipmentAsync();
            var availableEquipment = equipment.Where(eq => (eq.Amount.HasValue ? eq.Amount.Value : 0) > 0).ToList();
            EquipmentComboBox.ItemsSource = availableEquipment;

            var employees = await _databaseService.GetAllEmployersAsync();
            EmployeeComboBox.ItemsSource = employees;
        }

        private void IssueEquipmentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            var inventory = this.DataContext as Inventory;
            if (inventory == null)
            {
                args.Cancel = true;
                return;
            }
            if (inventory.ItemId <= 0)
            {
                args.Cancel = true;
                return;
            }

            if (inventory.EmployerId <= 0)
            {
                args.Cancel = true;
                return;
            }

            if (inventory.DateDebiting == null)
            {
                args.Cancel = true;
                return;
            }
        }

        private void IssueEquipmentDialog_CloseButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
        }
    }
}
