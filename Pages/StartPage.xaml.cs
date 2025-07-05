using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
using Page = iNKORE.UI.WPF.Modern.Controls.Page;
using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Pages;

namespace Registiq.Pages
{
    public partial class StartPage : Page
    {
        public event System.Action<string> SectionSelected;

        public StartPage()
        {
            InitializeComponent();
        }

        public void SetUsername(string username)
        {
            if (!string.IsNullOrEmpty(username))
            {
                var format = (string)FindResource("StartWelcome");
                txtWelcomeMessage.Text = string.Format(format, username);
            }
            else
            {
                txtWelcomeMessage.Text = (string)FindResource("Welcome");
            }
        }

        private void EquipmentCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Equipment");
        }

        private void SuppliesCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Consumables");
        }

        private void EmployeesCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Employees");
        }

        private void ReportsCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Reports");
        }

        private void SettingsCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Settings");
        }

        private void HomeCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Inventory");
        }

        private void StorageCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Equipment");
        }

        private void RepairsCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Repair");
        }

        private void SupplyCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Supplies");
        }

        private void StatisticsCard_Click(object sender, RoutedEventArgs e)
        {
            SectionSelected?.Invoke("Statistics");
        }
    }
}
