param(
    [string]$DatabasePath = (Join-Path $PSScriptRoot "..\Registiq.db")
)

$ErrorActionPreference = "Stop"

$resolvedDbPath = [System.IO.Path]::GetFullPath($DatabasePath)
$sqlitePath = Join-Path $PSScriptRoot "..\sqlite3.exe"
$tempSqlPath = Join-Path $PSScriptRoot "reset-db.generated.sql"

if (-not (Test-Path $sqlitePath)) {
    throw "sqlite3.exe not found at '$sqlitePath'."
}

if (-not (Test-Path $resolvedDbPath)) {
    throw "Database file not found at '$resolvedDbPath'."
}

$preferredOrder = @(
    "Logs",
    "Users",
    "EquipmentRepair",
    "EquipmentMovement",
    "Repair",
    "InventoryHistory",
    "Inventory",
    "EquipmentReceipts",
    "Equipment",
    "CategoryTranslations",
    "EquipmentCategory",
    "Cancellation",
    "Supplies",
    "SuppliesCategoryTranslations",
    "SuppliesCategory",
    "Employers"
)

$existingTablesRaw = & $sqlitePath $resolvedDbPath "SELECT name FROM sqlite_master WHERE type='table';"
$existingTables = @($existingTablesRaw | Where-Object { $_ -and $_ -ne "sqlite_sequence" })

$tablesToClear = foreach ($table in $preferredOrder) {
    if ($existingTables -contains $table) {
        $table
    }
}

$sqlLines = New-Object System.Collections.Generic.List[string]
$sqlLines.Add("PRAGMA foreign_keys = OFF;") | Out-Null
$sqlLines.Add("BEGIN TRANSACTION;") | Out-Null

foreach ($table in $tablesToClear) {
    $sqlLines.Add("DELETE FROM $table;") | Out-Null
}

if ($existingTables.Count -gt 0) {
    $sqlLines.Add("DELETE FROM sqlite_sequence;") | Out-Null
}

$sqlLines.Add("COMMIT;") | Out-Null
$sqlLines.Add("PRAGMA foreign_keys = ON;") | Out-Null

[System.IO.File]::WriteAllLines($tempSqlPath, $sqlLines)

try {
    Write-Host "Resetting database: $resolvedDbPath"
    if ($tablesToClear.Count -eq 0) {
        Write-Host "No known application tables found in database." -ForegroundColor Yellow
        return
    }

    Write-Host ("Clearing tables: " + ($tablesToClear -join ", "))
    & $sqlitePath -bail $resolvedDbPath ".read $tempSqlPath"
    Write-Host "Database cleared successfully." -ForegroundColor Green
}
finally {
    if (Test-Path $tempSqlPath) {
        Remove-Item $tempSqlPath -Force
    }
}
