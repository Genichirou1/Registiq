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
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class StatisticsPage : Page
    {
        private readonly DatabaseService _databaseService;

        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        public StatisticsPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += StatisticsPage_Loaded;
        }

        private async void StatisticsPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadReportsAsync();
        }

        private async Task LoadReportsAsync()
        {
            try
            {
                var equipment = await _databaseService.GetAllEquipmentAsync();
                var supplies = await _databaseService.GetAllSuppliesAsync();
                var inventory = await _databaseService.GetAllInventoryAsync();
                var employers = await _databaseService.GetAllEmployersAsync();

                double totalEquipmentValue = equipment.Where(e => e.Price.HasValue).Sum(e => e.Price.Value * (e.Amount ?? 0));
                TotalEquipmentValueTextBlock.Text = string.Format(GetString("TotalEquipmentValue"), totalEquipmentValue.ToString("C"));

                int totalEquipmentCount = equipment.Sum(e => e.Amount ?? 0);
                TotalEquipmentCountTextBlock.Text = string.Format(GetString("TotalEquipmentCount"), totalEquipmentCount);

                int issuedEquipmentCount = inventory.Count;
                IssuedEquipmentCountTextBlock.Text = string.Format(GetString("IssuedEquipmentCount"), issuedEquipmentCount);

                int totalEmployersCount = employers.Count;
                TotalEmployersCountTextBlock.Text = string.Format(GetString("TotalEmployersCount"), totalEmployersCount);

                int totalSuppliesCount = supplies.Sum(s => s.Amount ?? 0);
                TotalSuppliesCountTextBlock.Text = string.Format(GetString("TotalSuppliesCount"), totalSuppliesCount);

                var topEquipment = equipment.OrderByDescending(e => e.Amount).Take(5).ToList();
                TopEquipmentListView.ItemsSource = topEquipment;

                var topEmployers = inventory
                    .GroupBy(i => i.EmployerId)
                    .Select(g => new
                    {
                        Employer = employers.FirstOrDefault(e => e.EmployerId == g.Key),
                        Count = g.Count()
                    })
                    .Where(x => x.Employer != null)
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .Select(x => new { Name = x.Employer.FullName, Count = x.Count })
                    .ToList();
                TopEmployersListView.ItemsSource = topEmployers;

            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("ReportsLoadError"), ex.Message), 
                               GetString("Error"), 
                               MessageBoxButton.OK, 
                               MessageBoxImage.Error);
            }
        }
    }
}
