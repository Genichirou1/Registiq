using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace Registiq.Dialogs
{
    public partial class AddMovementDialog : ContentDialog
    {
        private readonly DatabaseService _databaseService;

        public AddMovementDialog(int? preselectedEquipmentId = null)
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            MovementDatePicker.SelectedDate = DateTime.Now;
            Loaded += async (s, e) => await LoadEquipmentAsync(preselectedEquipmentId);
        }

        private async Task LoadEquipmentAsync(int? preselectedEquipmentId)
        {
            try
            {
                var list = await _databaseService.GetAllEquipmentAsync();
                EquipmentComboBox.ItemsSource = list;
                if (preselectedEquipmentId.HasValue)
                {
                    EquipmentComboBox.SelectedValue = preselectedEquipmentId.Value;
                    EquipmentComboBox.IsEnabled = false;
                    PopulateCurrentAssignment(list.FirstOrDefault(e => e.ItemId == preselectedEquipmentId.Value));
                }
                else
                {
                    EquipmentComboBox.SelectionChanged += EquipmentComboBox_SelectionChanged;
                }
            }
            catch
            {
            }
        }

        private void EquipmentComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            PopulateCurrentAssignment(EquipmentComboBox.SelectedItem as Equipment);
        }

        private void PopulateCurrentAssignment(Equipment? equipment)
        {
            if (equipment == null)
            {
                return;
            }

            DepartmentTextBox.Text = equipment.CurrentDepartment ?? string.Empty;
            ResponsiblePersonTextBox.Text = equipment.CurrentResponsiblePerson ?? string.Empty;
        }

        private static string GetString(string key) => LocalizationManager.Instance.GetString(key);

        public bool ValidateFields()
        {
            if (EquipmentComboBox.SelectedValue == null)
            {
                MessageBox.Show(GetString("SelectEquipment"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (MovementDatePicker.SelectedDate == null)
            {
                MessageBox.Show(GetString("EnterName"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        public EquipmentMovement BuildMovement()
        {
            return new EquipmentMovement
            {
                EquipmentId = (int)EquipmentComboBox.SelectedValue,
                MovementDate = MovementDatePicker.SelectedDate ?? DateTime.Now,
                DocumentName = DocumentNameTextBox.Text,
                DocumentNumber = DocumentNumberTextBox.Text,
                Department = DepartmentTextBox.Text,
                ResponsiblePerson = ResponsiblePersonTextBox.Text
            };
        }
    }
}
