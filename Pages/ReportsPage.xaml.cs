using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Registiq.Localization;
using iNKORE.UI.WPF.Modern.Controls;
using iNKORE.UI.WPF.Modern.Controls.Helpers;
using System.Windows.Data;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;
using GridView = System.Windows.Controls.GridView;
using ClosedXML.Excel;
using Microsoft.Win32;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace Registiq.Pages
{
    public partial class ReportsPage : Page
    {
        private readonly DatabaseService _databaseService;
        private List<object> allReportItems = new List<object>();
        private List<object> filteredReportItems = new List<object>();
        private int currentPage = 1;
        private int totalPages = 1;
        private int pageSize = 12;

        public ReportsPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += ReportsPage_Loaded;
            SizeChanged += ReportsPage_SizeChanged;
        }

        private async void ReportsPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadReportDataAsync();
            RecalculatePageSize();
        }

        private void ReportsPage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculatePageSize();
        }

        private async Task LoadReportDataAsync()
        {
            var selectedType = (ReportTypeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (string.IsNullOrEmpty(selectedType)) return;
            switch (selectedType)
            {
                case var s when s == GetString("ReportType_Equipment"):
                    allReportItems = (await _databaseService.GetAllEquipmentAsync()).Select(e => new {
                        InventoryNumber = e.InventoryNumber,
                        Name = e.Title,
                        Department = e.CurrentDepartment,
                        ResponsiblePerson = e.CurrentResponsiblePerson,
                        Amount = e.Amount,
                        Price = e.Price,
                        DateLastReceipt = e.DateLastReceipt,
                        Category = e.Category?.Name
                    }).Cast<object>().ToList();
                    SetGridView(
                        new[] { "Report_Column_InventoryNumber", "Report_Column_Name", "Report_Column_Department", "Report_Column_ResponsiblePerson", "Report_Column_Amount", "Report_Column_Price", "Report_Column_DateLastReceipt", "Report_Column_Category" },
                        new[] { "InventoryNumber", "Name", "Department", "ResponsiblePerson", "Amount", "Price", "DateLastReceipt", "Category" });
                    break;
                case var s2 when s2 == GetString("ReportType_Inventory"):
                    allReportItems = (await _databaseService.GetAllInventoryAsync()).Select(i => new {
                        InventoryNumber = i.InventoryNumber,
                        Name = i.Item?.Title,
                        Status = i.Status,
                        Employer = i.Employer?.FullName,
                        DateDebiting = i.DateDebiting,
                        DisposalReason = i.DisposalReason,
                        Note = i.Note
                    }).Cast<object>().ToList();
                    SetGridView(
                        new[] { "Report_Column_InventoryNumber", "Report_Column_Name", "Report_Column_Status", "Report_Column_Employer", "Report_Column_DateDebiting", "Report_Column_DisposalReason", "Report_Column_Note" },
                        new[] { "InventoryNumber", "Name", "Status", "Employer", "DateDebiting", "DisposalReason", "Note" });
                    break;
                case var movementsType when movementsType == GetString("ReportType_Movements"):
                    allReportItems = (await _databaseService.GetAllEquipmentMovementsAsync()).Select(m => new {
                        MovementDate = m.MovementDate,
                        EquipmentName = m.Equipment?.Title,
                        DocumentName = m.DocumentName,
                        DocumentNumber = m.DocumentNumber,
                        Department = m.Department,
                        ResponsiblePerson = m.ResponsiblePerson
                    }).Cast<object>().ToList();
                    SetGridView(
                        new[] { "Date", "Report_Column_Name", "DocumentName", "DocumentNumber", "Report_Column_Department", "Report_Column_ResponsiblePerson" },
                        new[] { "MovementDate", "EquipmentName", "DocumentName", "DocumentNumber", "Department", "ResponsiblePerson" });
                    break;
                case var s3 when s3 == GetString("ReportType_Repairs"):
                    allReportItems = (await _databaseService.GetAllRepairsAsync()).Select(r => new {
                        RequestId = r.RequestId,
                        InventoryNumber = r.InventoryNumber,
                        DateRequest = r.DateRequest,
                        Status = r.Status,
                        Note = r.Note
                    }).Cast<object>().ToList();
                    SetGridView(new[] { "Report_Column_RequestId", "Report_Column_InventoryNumber", "Report_Column_DateRequest", "Report_Column_Status", "Report_Column_Note" },
                        new[] { "RequestId", "InventoryNumber", "DateRequest", "Status", "Note" });
                    break;
                case var s4 when s4 == GetString("ReportType_Consumables"):
                    allReportItems = (await _databaseService.GetAllSuppliesAsync()).Select(s => new {
                        Name = s.Title,
                        Amount = s.Amount,
                        DateLastReceipt = s.DateLastReceipt,
                        Category = s.Category?.Name
                    }).Cast<object>().ToList();
                    SetGridView(new[] { "Report_Column_Name", "Report_Column_Amount", "Report_Column_DateLastReceipt", "Report_Column_Category" },
                        new[] { "Name", "Amount", "DateLastReceipt", "Category" });
                    break;
                case var s5 when s5 == GetString("ReportType_Employees"):
                    allReportItems = (await _databaseService.GetAllEmployersAsync()).Select(emp => new {
                        FullName = emp.FullName,
                        Gender = emp.Gender,
                        Post = emp.Post,
                        MaterialResponsibility = emp.MaterialResponsibilityValue
                    }).Cast<object>().ToList();
                    SetGridView(new[] { "Report_Column_FullName", "Report_Column_Gender", "Report_Column_Post", "Report_Column_MaterialResponsibility" },
                        new[] { "FullName", "Gender", "Post", "MaterialResponsibility" });
                    break;
                case var s6 when s6 == GetString("ReportType_Receipts"):
                    allReportItems = (await _databaseService.GetAllEquipmentReceiptsAsync()).Select(r => new {
                        ReceiptId = r.ReceiptId,
                        Name = r.Item?.Title,
                        Amount = r.Amount,
                        Price = r.Price,
                        DateLastReceipt = r.DateReceipt,
                        Supplier = r.Supplier,
                        Note = r.Note
                    }).Cast<object>().ToList();
                    SetGridView(new[] { "Report_Column_ReceiptId", "Report_Column_Name", "Report_Column_Amount", "Report_Column_Price", "Report_Column_DateLastReceipt", "Report_Column_Supplier", "Report_Column_Note" },
                        new[] { "ReceiptId", "Name", "Amount", "Price", "DateLastReceipt", "Supplier", "Note" });
                    break;
            }
            ApplyFilter();
        }

        private void SetGridView(string[] headerKeys, string[] propertyNames)
        {
            var gridView = new GridView();
            for (int i = 0; i < headerKeys.Length; i++)
            {
                gridView.Columns.Add(new GridViewColumn
                {
                    Header = GetString(headerKeys[i]),
                    DisplayMemberBinding = new Binding(propertyNames[i])
                });
            }
            ReportListView.View = gridView;
        }

        private void ReportTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _ = LoadReportDataAsync();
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

        private void RecalculatePageSize()
        {
            if (ReportListView.ActualHeight > 0)
            {
                var itemHeight = 45;
                int newPageSize = Math.Max(1, (int)(ReportListView.ActualHeight / itemHeight));
                if (newPageSize != pageSize)
                {
                    pageSize = newPageSize;
                    totalPages = Math.Max(1, (int)Math.Ceiling(filteredReportItems.Count / (double)pageSize));
                    if (currentPage > totalPages) currentPage = totalPages;
                    if (currentPage < 1) currentPage = 1;
                    DisplayPage();
                }
            }
        }

        private void ApplyFilter()
        {
            filteredReportItems = allReportItems;
            totalPages = Math.Max(1, (int)Math.Ceiling(filteredReportItems.Count / (double)pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;
            DisplayPage();
        }

        private void DisplayPage()
        {
            var pageItems = filteredReportItems
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            ReportListView.ItemsSource = pageItems;
            PageNumberTextBlock.Text = $"{currentPage} / {totalPages}";
        }

        private string GetString(string key) => LocalizationManager.Instance.GetString(key);

        private async void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            currentPage = 1;
            await LoadReportDataAsync();
        }

        private void ExportToExcel_Click(object sender, RoutedEventArgs e)
        {
            if (filteredReportItems == null || filteredReportItems.Count == 0)
            {
                MessageBox.Show(GetString("NoDataToExport"), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = $"report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
            if (dialog.ShowDialog() != true)
                return;

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Report");
                var gridView = ReportListView.View as GridView;
                if (gridView == null) return;

                for (int i = 0; i < gridView.Columns.Count; i++)
                {
                    worksheet.Cell(1, i + 1).Value = gridView.Columns[i].Header?.ToString();
                }

                int row = 2;
                foreach (var item in filteredReportItems)
                {
                    for (int col = 0; col < gridView.Columns.Count; col++)
                    {
                        var propName = ((System.Windows.Data.Binding)((GridViewColumn)gridView.Columns[col]).DisplayMemberBinding)?.Path?.Path;
                        if (!string.IsNullOrEmpty(propName))
                        {
                            var value = item.GetType().GetProperty(propName)?.GetValue(item, null);
                            worksheet.Cell(row, col + 1).Value = value?.ToString() ?? string.Empty;
                        }
                    }
                    row++;
                }
                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(dialog.FileName);
            }
            if (Registiq.Properties.Settings.Default.OpenExcelAfterExport)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"{GetString("Error")}: {ex.Message}", GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            MessageBox.Show(GetString("ExportSuccess"), GetString("Success"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
} 
