using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Localization;
using System;
using System.Windows;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace Registiq.Dialogs
{
    public partial class DisposeEquipmentDialog : ContentDialog
    {
        public DisposeEquipmentDialog()
        {
            InitializeComponent();
            DisposalDatePicker.SelectedDate = DateTime.Now;
        }

        private static string GetString(string key) => LocalizationManager.Instance.GetString(key);

        public DateTime? DisposalDate => DisposalDatePicker.SelectedDate;

        public string DisposalReason => DisposalReasonTextBox.Text;

        public string Note => NoteTextBox.Text;

        public bool ValidateFields()
        {
            if (DisposalDatePicker.SelectedDate == null)
            {
                MessageBox.Show(GetString("EnterDisposalDate"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(DisposalReasonTextBox.Text))
            {
                MessageBox.Show(GetString("EnterDisposalReason"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }
    }
}
