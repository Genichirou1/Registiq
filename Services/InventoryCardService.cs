using ClosedXML.Excel;
using Registiq.Localization;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Registiq.Services
{
    public class InventoryCardService
    {
        private readonly DatabaseService _databaseService;

        public InventoryCardService()
        {
            _databaseService = new DatabaseService();
        }

        public InventoryCardService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        private static string T(string key) => LocalizationManager.Instance.GetString(key);

        public Task<bool> GenerateInventoryCard(int equipmentId, string filePath)
        {
            return GenerateInventoryCardAsync(equipmentId, filePath);
        }

        public async Task<bool> GenerateInventoryCardAsync(int equipmentId, string filePath)
        {
            var equipment = await _databaseService.GetEquipmentByIdAsync(equipmentId);
            if (equipment == null)
            {
                return false;
            }

            var movements = await _databaseService.GetMovementsByEquipmentIdAsync(equipmentId);
            var repairs = await _databaseService.GetRepairsByEquipmentIdAsync(equipmentId);

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("0504031");

            int row = 1;

            var titleCell = sheet.Cell(row, 1);
            titleCell.Value = string.Format(T("InventoryCard_Title"), equipment.CardNumber ?? "—");
            sheet.Range(row, 1, row, 4).Merge();
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontSize = 14;
            titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row += 2;

            // Раздел 1: Сведения об объекте
            sheet.Cell(row, 1).Value = T("InventoryCard_Section1");
            sheet.Range(row, 1, row, 4).Merge();
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;

            row = WriteField(sheet, row, T("EquipmentName"), equipment.Title);
            row = WriteField(sheet, row, T("Category"), equipment.Category?.Name);
            row = WriteField(sheet, row, T("InventoryNumber"), equipment.InventoryNumber);
            row = WriteField(sheet, row, T("CardNumber"), equipment.CardNumber);
            row = WriteField(sheet, row, T("OkofCode"), equipment.OkofCode);
            row = WriteField(sheet, row, T("DepreciationGroup"), equipment.DepreciationGroup?.ToString());
            row = WriteField(sheet, row, T("AssetType"), equipment.AssetType);
            row = WriteField(sheet, row, T("AccountNumber"), equipment.AccountNumber);
            row = WriteField(sheet, row, T("Department"), equipment.CurrentDepartment);
            row = WriteField(sheet, row, T("ResponsiblePerson"), equipment.CurrentResponsiblePerson);
            row = WriteField(sheet, row, T("AccountingAcceptanceDate"),
                equipment.AccountingAcceptanceDate?.ToString("dd.MM.yyyy"));
            row = WriteField(sheet, row, T("Amount"), equipment.Amount?.ToString());
            row = WriteField(sheet, row, T("Date"),
                equipment.DateLastReceipt?.ToString("dd.MM.yyyy"));
            row++;

            // Раздел 2: Стоимость и амортизация
            sheet.Cell(row, 1).Value = T("InventoryCard_Section2");
            sheet.Range(row, 1, row, 4).Merge();
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;

            row = WriteField(sheet, row, T("BalanceValue"), FormatMoney(equipment.BalanceValue));
            row = WriteField(sheet, row, T("AccumulatedDepreciation"), FormatMoney(equipment.AccumulatedDepreciation));
            row = WriteField(sheet, row, T("ResidualValue"), FormatMoney(equipment.ResidualValue));
            row++;

            // Раздел 3: Сведения о принятии к учёту и о выбытии
            sheet.Cell(row, 1).Value = T("InventoryCard_Section3");
            sheet.Range(row, 1, row, 5).Merge();
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;

            string[] movementHeaders = {
                T("Date"), T("DocumentName"), T("DocumentNumber"),
                T("Department"), T("ResponsiblePerson")
            };
            for (int i = 0; i < movementHeaders.Length; i++)
            {
                var c = sheet.Cell(row, i + 1);
                c.Value = movementHeaders[i];
                c.Style.Font.Bold = true;
                c.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            }
            row++;

            if (movements.Count == 0)
            {
                sheet.Cell(row, 1).Value = T("InventoryCard_NoData");
                sheet.Range(row, 1, row, 5).Merge();
                row++;
            }
            else
            {
                foreach (var m in movements)
                {
                    sheet.Cell(row, 1).Value = m.MovementDate.ToString("dd.MM.yyyy");
                    sheet.Cell(row, 2).Value = m.DocumentName ?? string.Empty;
                    sheet.Cell(row, 3).Value = m.DocumentNumber ?? string.Empty;
                    sheet.Cell(row, 4).Value = m.Department ?? string.Empty;
                    sheet.Cell(row, 5).Value = m.ResponsiblePerson ?? string.Empty;
                    row++;
                }
            }
            row++;

            // Раздел 4: Сведения о ремонтах
            sheet.Cell(row, 1).Value = T("InventoryCard_Section4");
            sheet.Range(row, 1, row, 4).Merge();
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            row++;

            string[] repairHeaders = {
                T("Date"), T("DocumentName"), T("DocumentNumber"), T("RepairCost")
            };
            for (int i = 0; i < repairHeaders.Length; i++)
            {
                var c = sheet.Cell(row, i + 1);
                c.Value = repairHeaders[i];
                c.Style.Font.Bold = true;
                c.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            }
            row++;

            if (repairs.Count == 0)
            {
                sheet.Cell(row, 1).Value = T("InventoryCard_NoData");
                sheet.Range(row, 1, row, 4).Merge();
                row++;
            }
            else
            {
                foreach (var r in repairs)
                {
                    sheet.Cell(row, 1).Value = r.RepairDate.ToString("dd.MM.yyyy");
                    sheet.Cell(row, 2).Value = r.DocumentName ?? string.Empty;
                    sheet.Cell(row, 3).Value = r.DocumentNumber ?? string.Empty;
                    sheet.Cell(row, 4).Value = FormatMoney(r.RepairCost);
                    row++;
                }
            }

            sheet.Columns().AdjustToContents();

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            workbook.SaveAs(filePath);
            return true;
        }

        private static int WriteField(IXLWorksheet sheet, int row, string label, string? value)
        {
            sheet.Cell(row, 1).Value = label;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 2).Value = value ?? string.Empty;
            sheet.Range(row, 2, row, 4).Merge();
            return row + 1;
        }

        private static string FormatMoney(decimal? value)
        {
            return value.HasValue ? value.Value.ToString("N2") + " ₽" : string.Empty;
        }
    }
}
