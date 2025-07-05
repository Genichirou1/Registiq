using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using System.Windows;

namespace Registiq.Dialogs
{
    /// <summary>
    /// Логика взаимодействия для AddEmployeeDialog.xaml
    /// </summary>
    public partial class AddEmployeeDialog : ContentDialog
    {
        public Employer Employee { get; private set; }

        public AddEmployeeDialog()
        {
            InitializeComponent();
            Employee = new Employer();
            this.DataContext = Employee;
            
            this.PrimaryButtonClick += AddEmployeeDialog_PrimaryButtonClick;
            this.CloseButtonClick += AddEmployeeDialog_CloseButtonClick;
        }

        private void AddEmployeeDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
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

        private void AddEmployeeDialog_CloseButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
        }
    }
} 