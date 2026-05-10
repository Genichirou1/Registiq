param(
    [string]$DatabasePath = (Join-Path $PSScriptRoot "..\Registiq.db"),
    [switch]$NoBackup
)

$ErrorActionPreference = "Stop"

$resolvedDbPath = [System.IO.Path]::GetFullPath($DatabasePath)
$sqlitePath     = Join-Path $PSScriptRoot "..\sqlite3.exe"
$sqlScriptPath  = Join-Path $PSScriptRoot "seed-ogti.sql"

if (-not (Test-Path $sqlitePath)) {
    throw "sqlite3.exe not found at: '$sqlitePath'"
}
if (-not (Test-Path $resolvedDbPath)) {
    throw "Database file not found at: '$resolvedDbPath'. Run the application at least once first so it creates the schema."
}
if (-not (Test-Path $sqlScriptPath)) {
    throw "SQL script not found at: '$sqlScriptPath'"
}

function Invoke-Sqlite {
    param([string]$Sql)
    $output = & $sqlitePath $resolvedDbPath $Sql 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "sqlite3 failed: $output"
    }
    return $output
}

function Get-TableColumns {
    param([string]$Table)
    $rows = & $sqlitePath $resolvedDbPath "PRAGMA table_info($Table);"
    $cols = @()
    foreach ($row in $rows) {
        $parts = $row -split '\|'
        if ($parts.Length -ge 2) {
            $cols += $parts[1]
        }
    }
    return $cols
}

function Add-ColumnIfMissing {
    param(
        [string]$Table,
        [string]$Column,
        [string]$Type
    )
    $existing = Get-TableColumns -Table $Table
    if (-not ($existing -contains $Column)) {
        Write-Host "  + adding $Table.$Column ($Type)"
        Invoke-Sqlite -Sql "ALTER TABLE $Table ADD COLUMN $Column $Type;" | Out-Null
    }
}

if (-not $NoBackup) {
    $backupPath = "$resolvedDbPath.backup_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
    Copy-Item -Path $resolvedDbPath -Destination $backupPath
    Write-Host "Backup created: $backupPath" -ForegroundColor Yellow
}

Write-Host "Ensuring form 0504031 schema is present..."
Add-ColumnIfMissing -Table "Equipment" -Column "CardNumber"               -Type "TEXT"
Add-ColumnIfMissing -Table "Equipment" -Column "OkofCode"                 -Type "TEXT"
Add-ColumnIfMissing -Table "Equipment" -Column "DepreciationGroup"        -Type "INTEGER"
Add-ColumnIfMissing -Table "Equipment" -Column "AssetType"                -Type "TEXT"
Add-ColumnIfMissing -Table "Equipment" -Column "AccountNumber"            -Type "TEXT"
Add-ColumnIfMissing -Table "Equipment" -Column "AccountingAcceptanceDate" -Type "DATETIME"
Add-ColumnIfMissing -Table "Equipment" -Column "BalanceValue"             -Type "DECIMAL(18,2)"
Add-ColumnIfMissing -Table "Equipment" -Column "AccumulatedDepreciation"  -Type "DECIMAL(18,2)"

Invoke-Sqlite -Sql @"
CREATE TABLE IF NOT EXISTS EquipmentMovement (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EquipmentID INTEGER NOT NULL,
    MovementDate DATETIME NOT NULL,
    DocumentName TEXT,
    DocumentNumber TEXT,
    Department TEXT,
    ResponsiblePerson TEXT,
    FOREIGN KEY (EquipmentID) REFERENCES Equipment(ItemID)
);
"@ | Out-Null

Invoke-Sqlite -Sql "CREATE INDEX IF NOT EXISTS idx_equipmentmovement_equipmentid ON EquipmentMovement(EquipmentID);" | Out-Null

Invoke-Sqlite -Sql @"
CREATE TABLE IF NOT EXISTS EquipmentRepair (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EquipmentID INTEGER NOT NULL,
    RepairDate DATETIME NOT NULL,
    DocumentName TEXT,
    DocumentNumber TEXT,
    RepairCost DECIMAL(18,2),
    FOREIGN KEY (EquipmentID) REFERENCES Equipment(ItemID)
);
"@ | Out-Null

Invoke-Sqlite -Sql "CREATE INDEX IF NOT EXISTS idx_equipmentrepair_equipmentid ON EquipmentRepair(EquipmentID);" | Out-Null

Write-Host "Seeding OGTI database: $resolvedDbPath"
& $sqlitePath -bail $resolvedDbPath ".read $sqlScriptPath"
if ($LASTEXITCODE -ne 0) {
    throw "Seeding failed."
}

Write-Host ""
Write-Host "Done. Test users:" -ForegroundColor Green
Write-Host "  owner    / owner123"
Write-Host "  admin    / admin123"
Write-Host "  operator / operator123"