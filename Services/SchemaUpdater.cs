using Microsoft.EntityFrameworkCore;
using Registiq.Context;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Registiq.Services
{
    public static class SchemaUpdater
    {
        public static async Task EnsureInventoryCardSchemaAsync()
        {
            using var context = new AppDbContext();
            var connection = context.Database.GetDbConnection();
            await connection.OpenAsync();

            await EnsureColumnAsync(context, "Equipment", "CardNumber", "TEXT");
            await EnsureColumnAsync(context, "Equipment", "InventoryNumber", "TEXT");
            await EnsureColumnAsync(context, "Equipment", "OkofCode", "TEXT");
            await EnsureColumnAsync(context, "Equipment", "DepreciationGroup", "INTEGER");
            await EnsureColumnAsync(context, "Equipment", "AssetType", "TEXT");
            await EnsureColumnAsync(context, "Equipment", "AccountNumber", "TEXT");
            await EnsureColumnAsync(context, "Equipment", "AccountingAcceptanceDate", "DATETIME");
            await EnsureColumnAsync(context, "Equipment", "BalanceValue", "DECIMAL(18,2)");
            await EnsureColumnAsync(context, "Equipment", "AccumulatedDepreciation", "DECIMAL(18,2)");
            await EnsureColumnAsync(context, "Equipment", "CurrentDepartment", "TEXT");
            await EnsureColumnAsync(context, "Equipment", "CurrentResponsiblePerson", "TEXT");
            await EnsureColumnAsync(context, "Inventory", "DisposalReason", "TEXT");

            await context.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS EquipmentMovement (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    EquipmentID INTEGER NOT NULL,
                    MovementDate DATETIME NOT NULL,
                    DocumentName TEXT,
                    DocumentNumber TEXT,
                    Department TEXT,
                    ResponsiblePerson TEXT,
                    FOREIGN KEY (EquipmentID) REFERENCES Equipment(ItemID)
                );");
            await context.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS idx_equipmentmovement_equipmentid ON EquipmentMovement(EquipmentID);");

            await context.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS EquipmentRepair (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    EquipmentID INTEGER NOT NULL,
                    RepairDate DATETIME NOT NULL,
                    DocumentName TEXT,
                    DocumentNumber TEXT,
                    RepairCost DECIMAL(18,2),
                    FOREIGN KEY (EquipmentID) REFERENCES Equipment(ItemID)
                );");
            await context.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS idx_equipmentrepair_equipmentid ON EquipmentRepair(EquipmentID);");
        }

        private static async Task EnsureColumnAsync(AppDbContext context, string table, string column, string type)
        {
            var existing = await GetColumnsAsync(context, table);
            if (!existing.Contains(column))
            {
                await context.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} ADD COLUMN {column} {type};");
            }
        }

        private static async Task<HashSet<string>> GetColumnsAsync(AppDbContext context, string table)
        {
            var columns = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var connection = context.Database.GetDbConnection();
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info({table});";

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                columns.Add(reader.GetString(1));
            }
            return columns;
        }
    }
}
