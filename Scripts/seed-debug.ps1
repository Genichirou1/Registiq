param(
    [string]$DatabasePath = (Join-Path $PSScriptRoot "..\Registiq.db"),
    [int]$RowCount = 500
)

$ErrorActionPreference = "Stop"

function Escape-SqlString {
    param([string]$Value)

    if ($null -eq $Value) {
        return "NULL"
    }

    return "'" + $Value.Replace("'", "''") + "'"
}

function Sql-Value {
    param($Value)

    if ($null -eq $Value) {
        return "NULL"
    }

    if ($Value -is [string]) {
        return Escape-SqlString -Value $Value
    }

    if ($Value -is [DateTime]) {
        return Escape-SqlString -Value $Value.ToString("yyyy-MM-dd HH:mm:ss")
    }

    if ($Value -is [bool]) {
        return $(if ($Value) { "1" } else { "0" })
    }

    if ($Value -is [double] -or $Value -is [float] -or $Value -is [decimal]) {
        return $Value.ToString([System.Globalization.CultureInfo]::InvariantCulture)
    }

    return [string]$Value
}

function Add-Insert {
    param(
        [System.Text.StringBuilder]$Builder,
        [string]$Table,
        [string[]]$Columns,
        [object[]]$Values
    )

    $sqlValues = $Values | ForEach-Object { Sql-Value $_ }
    [void]$Builder.AppendLine("INSERT INTO $Table ($($Columns -join ', ')) VALUES ($($sqlValues -join ', '));")
}

$resolvedDbPath = [System.IO.Path]::GetFullPath($DatabasePath)
$sqlitePath = Join-Path $PSScriptRoot "..\sqlite3.exe"
$tempSqlPath = Join-Path $PSScriptRoot "seed-debug.generated.sql"

if (-not (Test-Path $sqlitePath)) {
    throw "sqlite3.exe not found at '$sqlitePath'."
}

if (-not (Test-Path $resolvedDbPath)) {
    throw "Database file not found at '$resolvedDbPath'."
}

$sha256 = [System.Security.Cryptography.SHA256]::Create()
$ownerHash = [Convert]::ToBase64String($sha256.ComputeHash([System.Text.Encoding]::UTF8.GetBytes("owner123")))
$adminHash = [Convert]::ToBase64String($sha256.ComputeHash([System.Text.Encoding]::UTF8.GetBytes("admin123")))
$operatorHash = [Convert]::ToBase64String($sha256.ComputeHash([System.Text.Encoding]::UTF8.GetBytes("operator123")))

$builder = [System.Text.StringBuilder]::new()
[void]$builder.AppendLine("PRAGMA foreign_keys = OFF;")
[void]$builder.AppendLine("BEGIN TRANSACTION;")
[void]$builder.AppendLine("")

$deleteTables = @(
    "Logs",
    "Users",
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

foreach ($table in $deleteTables) {
    [void]$builder.AppendLine("DELETE FROM $table;")
}
[void]$builder.AppendLine("DELETE FROM sqlite_sequence;")
[void]$builder.AppendLine("")

Add-Insert -Builder $builder -Table "Users" -Columns @("UserID", "Username", "PasswordHash", "Role") -Values @(1, "owner", $ownerHash, "Owner")
Add-Insert -Builder $builder -Table "Users" -Columns @("UserID", "Username", "PasswordHash", "Role") -Values @(2, "admin", $adminHash, "Administrator")
Add-Insert -Builder $builder -Table "Users" -Columns @("UserID", "Username", "PasswordHash", "Role") -Values @(3, "operator", $operatorHash, "Operator")
[void]$builder.AppendLine("")

$genders = @("Male", "Female")
$statuses = @("Issued", "Working", "Available", "In Repair", "Disposed")
$repairStatuses = @("Pending", "In Progress", "Completed", "Cancelled")
$suppliers = @("TechSupply", "OfficeMarket", "NetInfra", "MobileHub", "DisplayTrade")
$actions = @("Issued", "Moved", "Checked", "In Repair", "Disposed")

for ($i = 1; $i -le $RowCount; $i++) {
    $gender = $genders[$i % $genders.Count]
    Add-Insert -Builder $builder -Table "Employers" -Columns @("EmployerID", "FullName", "Gender", "Post") -Values @(
        $i,
        "Employee $i",
        $gender,
        "Department Specialist $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    Add-Insert -Builder $builder -Table "EquipmentCategory" -Columns @("CategoryID", "Name") -Values @(
        $i,
        "Equipment Category $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $language = if ($i % 2 -eq 0) { "ru-RU" } else { "en-US" }
    $name = if ($language -eq "ru-RU") { "Категория оборудования $i" } else { "Equipment Category $i" }
    Add-Insert -Builder $builder -Table "CategoryTranslations" -Columns @("TranslationID", "CategoryType", "CategoryID", "LanguageCode", "Name") -Values @(
        $i,
        "Equipment",
        $i,
        $language,
        $name
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $amount = (5 + ($i % 46))
    $price = (25000 + ($i * 137.5))
    $date = ([DateTime]"2026-01-01 09:00:00").AddDays($i % 90)
    Add-Insert -Builder $builder -Table "Equipment" -Columns @("ItemID", "Title", "Amount", "Price", "DateLastReceipt", "CategoryID") -Values @(
        $i,
        "Equipment Item $i",
        $amount,
        [Math]::Round($price, 2),
        $date,
        $i
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $price = (25000 + ($i * 137.5))
    $date = ([DateTime]"2026-01-10 11:00:00").AddDays($i % 75)
    $supplier = $suppliers[$i % $suppliers.Count]
    Add-Insert -Builder $builder -Table "EquipmentReceipts" -Columns @("ReceiptID", "ItemID", "Amount", "Price", "DateReceipt", "Supplier", "Note") -Values @(
        $i,
        $i,
        (1 + ($i % 12)),
        [Math]::Round($price, 2),
        $date,
        $supplier,
        "Receipt batch $i for equipment item $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    Add-Insert -Builder $builder -Table "SuppliesCategory" -Columns @("CategoryID", "Name") -Values @(
        $i,
        "Supply Category $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $language = if ($i % 2 -eq 0) { "ru-RU" } else { "en-US" }
    $name = if ($language -eq "ru-RU") { "Категория расходников $i" } else { "Supply Category $i" }
    Add-Insert -Builder $builder -Table "SuppliesCategoryTranslations" -Columns @("TranslationID", "CategoryID", "LanguageCode", "Name") -Values @(
        $i,
        $i,
        $language,
        $name
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $date = ([DateTime]"2026-01-03 08:30:00").AddDays($i % 60)
    Add-Insert -Builder $builder -Table "Supplies" -Columns @("SuppliesID", "Title", "Amount", "DateLastReceipt", "CategoryID") -Values @(
        $i,
        "Supply Item $i",
        (10 + ($i % 120)),
        $date,
        $i
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $status = $statuses[$i % $statuses.Count]
    $employerId = if ($status -eq "Available" -or $status -eq "Working") { $null } else { (($i - 1) % $RowCount) + 1 }
    $dateDebiting = if ($status -eq "Disposed") { ([DateTime]"2026-02-01 18:00:00").AddDays($i % 20) } else { $null }
    Add-Insert -Builder $builder -Table "Inventory" -Columns @("InventoryNumber", "ItemID", "Status", "EmployerID", "DateDebiting", "Note") -Values @(
        $i,
        $i,
        $status,
        $employerId,
        $dateDebiting,
        "Inventory note $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $action = $actions[$i % $actions.Count]
    $employerId = (($i - 1) % $RowCount) + 1
    $date = ([DateTime]"2026-01-05 10:00:00").AddHours($i)
    Add-Insert -Builder $builder -Table "InventoryHistory" -Columns @("HistoryID", "InventoryNumber", "EmployerID", "DateChange", "Action", "Note") -Values @(
        $i,
        $i,
        $employerId,
        $date,
        $action,
        "History entry $i for inventory $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $status = $repairStatuses[$i % $repairStatuses.Count]
    $date = ([DateTime]"2026-01-15 14:15:00").AddDays($i % 50)
    Add-Insert -Builder $builder -Table "Repair" -Columns @("RequestID", "InventoryNumber", "DateRequest", "Status", "Note") -Values @(
        $i,
        $i,
        $date,
        $status,
        "Repair request $i for inventory $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $date = ([DateTime]"2026-01-18 12:00:00").AddDays($i % 45)
    Add-Insert -Builder $builder -Table "Cancellation" -Columns @("CancellationID", "SuppliesID", "Amount", "DateCancellation", "Note") -Values @(
        $i,
        $i,
        (1 + ($i % 7)),
        $date,
        "Supply write-off $i"
    )
}
[void]$builder.AppendLine("")

for ($i = 1; $i -le $RowCount; $i++) {
    $userId = (($i - 1) % 3) + 1
    $date = ([DateTime]"2026-01-01 08:00:00").AddMinutes($i * 17)
    Add-Insert -Builder $builder -Table "Logs" -Columns @("LogID", "UserID", "Action", "Timestamp") -Values @(
        $i,
        $userId,
        "Debug activity log entry $i",
        $date
    )
}
[void]$builder.AppendLine("")

[void]$builder.AppendLine("COMMIT;")
[void]$builder.AppendLine("PRAGMA foreign_keys = ON;")

[System.IO.File]::WriteAllText($tempSqlPath, $builder.ToString(), [System.Text.Encoding]::UTF8)

try {
    Write-Host "Seeding debug database: $resolvedDbPath"
    Write-Host "Rows per table: $RowCount"
    & $sqlitePath -bail $resolvedDbPath ".read $tempSqlPath"

    Write-Host ""
    Write-Host "Done. Test users:" -ForegroundColor Green
    Write-Host "  owner / owner123"
    Write-Host "  admin / admin123"
    Write-Host "  operator / operator123"
}
finally {
    if (Test-Path $tempSqlPath) {
        Remove-Item $tempSqlPath -Force
    }
}
