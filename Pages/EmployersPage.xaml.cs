using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using Registiq.Dialogs;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class EmployersPage : Page
    {
        private string GetString(string key)
        {
            return LocalizationManager.Instance.GetString(key);
        }

        private ObservableCollection<Employer> allEmployees;
        private ICollectionView employeesView;
        private List<Employer> filteredEmployees;
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 10;
        private readonly DatabaseService _databaseService;

        public EmployersPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += EmployersPage_Loaded;
            SizeChanged += EmployersPage_SizeChanged;
            FullNameFilterTextBox.TextChanged += FilterChanged;
            PostFilterTextBox.TextChanged += FilterChanged;
            GenderFilterComboBox.SelectionChanged += FilterChanged;
            MaterialResponsibilitySlider.ValueChanged += FilterChanged;
        }

        private async void EmployersPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private void EmployersPage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                var employers = await _databaseService.GetAllEmployersAsync();
                allEmployees = new ObservableCollection<Employer>(employers);
                employeesView = CollectionViewSource.GetDefaultView(allEmployees);
                
                double maxResponsibility = allEmployees.Any() ? allEmployees.Max(e => e.MaterialResponsibilityValue) : 1000000;
                MaterialResponsibilitySlider.Maximum = maxResponsibility;
                MaterialResponsibilitySlider.Value = maxResponsibility;
                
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
            if (!IsLoaded) return;
            string fullName = FullNameFilterTextBox.Text?.ToLower() ?? "";
            string post = PostFilterTextBox.Text?.ToLower() ?? "";
            string gender = (GenderFilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? GetString("All");
            double maxResponsibility = MaterialResponsibilitySlider.Value;

            filteredEmployees = allEmployees
                .Where(e => (string.IsNullOrEmpty(fullName) || (e.FullName?.ToLower().Contains(fullName) == true))
                         && (string.IsNullOrEmpty(post) || (e.Post?.ToLower().Contains(post) == true))
                         && (gender == GetString("All") || e.Gender == gender)
                         && (e.MaterialResponsibilityValue <= maxResponsibility))
                .ToList();

            totalPages = Math.Max(1, (int)Math.Ceiling(filteredEmployees.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            if (!IsLoaded) return;
            var pageItems = filteredEmployees
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            EmployeesListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = $"{currentPage} / {totalPages}";
        }

        private void RecalculatePageSize()
        {
            if (!IsLoaded) return;
            if (EmployeesListView.ActualHeight > 0)
            {
                var itemHeight = 30; 
                int newPageSize = Math.Max(1, (int)(EmployeesListView.ActualHeight / itemHeight));
                if (newPageSize != pageSize)
                {
                    pageSize = newPageSize;
                    totalPages = Math.Max(1, (int)Math.Ceiling(filteredEmployees.Count / (double)pageSize));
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

        private async void addButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddEmployeeDialog
            {
                Title = GetString("AddEmployee"),
                PrimaryButtonText = GetString("Save"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                try
                {
                    var newEmployer = dialog.DataContext as Employer;
                    bool success = await _databaseService.AddEmployerAsync(newEmployer);
                    if (success)
                    {
                        MessageBox.Show(GetString("EmployeeAdded"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        MessageBox.Show(GetString("AddEmployeeError"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("AddError"), ex.Message));
                }
            }
        }

        private async void deleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedEmployee = EmployeesListView.SelectedItem as Employer;
            if (selectedEmployee == null)
            {
                MessageBox.Show(GetString("SelectEmployeeToDelete"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                string.Format(GetString("DeleteEmployeeConfirm"), selectedEmployee.FullName),
                GetString("Confirm"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = await _databaseService.DeleteEmployerAsync(selectedEmployee.EmployerId);
                    if (success)
                    {
                        MessageBox.Show(GetString("EmployeeDeleted"));
                        await LoadDataAsync();
                    }
                    else
                    {
                        MessageBox.Show(GetString("DeleteEmployeeError"));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(GetString("DeleteError"), ex.Message));
                }
            }
        }
    }
}
