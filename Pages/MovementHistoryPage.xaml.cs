using ClosedXML.Excel;
using iNKORE.UI.WPF.Modern.Controls;
using Microsoft.Win32;
using Registiq.Dialogs;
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
    public partial class MovementHistoryPage : Page
    {
        private readonly DatabaseService _databaseService;
        private List<EquipmentMovement> _allMovements = new List<EquipmentMovement>();
        private List<EquipmentMovement> _filtered = new List<EquipmentMovement>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _pageSize = 13;

        public MovementHistoryPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += MovementHistoryPage_Loaded;
            SizeChanged += (s, e) => RecalculatePageSize();
            MovementListView.SizeChanged += (s, e) => RecalculatePageSize();
        }

        private static string GetString(string key) => LocalizationManager.Instance.GetString(key);

        private async void MovementHistoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            addButton.IsEnabled = UserRoleHelper.CanModifyAssets(UserSession.CurrentUser);
            await LoadAsync();
            RecalculatePageSize();
        }

        private async Task LoadAsync()
        {
            try
            {
                _allMovements = await _databaseService.GetAllEquipmentMovementsAsync();
                EquipmentFilterComboBox.ItemsSource = await _databaseService.GetAllEquipmentAsync();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("LoadError"), ex.Message), GetString("Error"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            _currentPage = 1;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (!IsLoaded) return;

            var selectedEquipmentId = EquipmentFilterComboBox.SelectedValue as int?;
            var selectedDate = DateFilterPicker.SelectedDate;

            _filtered = _allMovements
                .Where(m => (selectedEquipmentId == null || m.EquipmentId == selectedEquipmentId.Value)
                            && (selectedDate == null || m.MovementDate.Date == selectedDate.Value.Date))
                .ToList();

            _totalPages = Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)_pageSize));
            if (_currentPage > _totalPages) _currentPage = _totalPages;
            if (_currentPage < 1) _currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            if (!IsLoaded) return;
            var pageItems = _filtered
                .Skip((_currentPage - 1) * _pageSize)
                .Take(_pageSize)
                .ToList();

            MovementListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = string.Format(GetString("PageNumber"), _currentPage, _totalPages);
        }

        private void RecalculatePageSize()
        {
            const double rowHeight = 45.0;
            double availableHeight = MovementListView.ActualHeight;
            if (availableHeight <= 0) return;

            int newPageSize = (int)(availableHeight / rowHeight);
            if (newPageSize < 1) newPageSize = 1;

            if (newPageSize != _pageSize)
            {
                _pageSize = newPageSize;
                ApplyFilter();
            }
        }

        private void PreviousPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                DisplayPage();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage < _totalPages)
            {
                _currentPage++;
                DisplayPage();
            }
        }

        private void ClearFilterButton_Click(object sender, RoutedEventArgs e)
        {
            EquipmentFilterComboBox.SelectedItem = null;
            DateFilterPicker.SelectedDate = null;
            _currentPage = 1;
            ApplyFilter();
        }

        private async void addButton_Click(object sender, RoutedEventArgs e)
        {
            var preselected = EquipmentFilterComboBox.SelectedValue as int?;
            var dialog = new AddMovementDialog(preselected)
            {
                Title = GetString("AddMovement"),
                PrimaryButtonText = GetString("Add"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary) return;
            if (!dialog.ValidateFields()) return;

            var movement = dialog.BuildMovement();
            var ok = await _databaseService.AddEquipmentMovementAsync(movement);
            if (ok)
            {
                MessageBox.Show(GetString("MovementAdded"), GetString("Success"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadAsync();
            }
            else
            {
                MessageBox.Show(GetString("AddError"), GetString("Error"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void exportButton_Click(object sender, RoutedEventArgs e)
        {
            if (_filtered == null || _filtered.Count == 0)
            {
                MessageBox.Show(GetString("NoDataToExport"), GetString("Error"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = $"movements_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
            if (dialog.ShowDialog() != true) return;

            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.Worksheets.Add("Movements");
                string[] headers = {
                    GetString("Date"),
                    GetString("EquipmentName"),
                    GetString("DocumentName"),
                    GetString("DocumentNumber"),
                    GetString("Department"),
                    GetString("ResponsiblePerson")
                };
                for (int i = 0; i < headers.Length; i++)
                {
                    var c = sheet.Cell(1, i + 1);
                    c.Value = headers[i];
                    c.Style.Font.Bold = true;
                }

                int row = 2;
                foreach (var m in _filtered)
                {
                    sheet.Cell(row, 1).Value = m.MovementDate.ToString("dd.MM.yyyy");
                    sheet.Cell(row, 2).Value = m.Equipment?.Title ?? string.Empty;
                    sheet.Cell(row, 3).Value = m.DocumentName ?? string.Empty;
                    sheet.Cell(row, 4).Value = m.DocumentNumber ?? string.Empty;
                    sheet.Cell(row, 5).Value = m.Department ?? string.Empty;
                    sheet.Cell(row, 6).Value = m.ResponsiblePerson ?? string.Empty;
                    row++;
                }

                sheet.Columns().AdjustToContents();
                workbook.SaveAs(dialog.FileName);
            }

            if (Registiq.Properties.Settings.Default.OpenExcelAfterExport)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName)
                    {
                        UseShellExecute = true
                    });
                }
                catch
                {
                }
            }
            MessageBox.Show(GetString("ExportSuccess"), GetString("Success"),
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
