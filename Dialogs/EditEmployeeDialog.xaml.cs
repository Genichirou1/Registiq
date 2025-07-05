using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using System.Windows;

namespace Registiq.Dialogs
{
    public partial class EditEmployeeDialog : ContentDialog
    {
        public Employer Employee { get; private set; }

        public EditEmployeeDialog(Employer employer)
        {
            InitializeComponent();
            Employee = employer;
            this.DataContext = Employee;
            
            this.PrimaryButtonClick += EditEmployeeDialog_PrimaryButtonClick;
            this.CloseButtonClick += EditEmployeeDialog_CloseButtonClick;
        }

        private void EditEmployeeDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            if (string.IsNullOrWhiteSpace(Employee.FullName))
            {
                args.Cancel = true;
                return;
            }
            
            if (string.IsNullOrWhiteSpace(Employee.Post))
            {
                args.Cancel = true;
                return;
            }
        }

        private void EditEmployeeDialog_CloseButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
        }
    }
} 