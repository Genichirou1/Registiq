using System;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;

namespace Registiq.Entities;

public partial class Equipment : INotifyPropertyChanged
{
    public int ItemId { get; set; }

    public string? Title { get; set; }

    public int? Amount { get; set; }

    public double? Price { get; set; }

    public DateTime? DateLastReceipt { get; set; }

    public int? CategoryId { get; set; }

    public virtual EquipmentCategory? Category { get; set; }

    public virtual ICollection<EquipmentReceipt> EquipmentReceipts { get; set; } = new List<EquipmentReceipt>();

    public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();

    // --- Поля унифицированной формы 0504031 ---

    private string? _cardNumber;
    public string? CardNumber
    {
        get => _cardNumber;
        set { _cardNumber = value; OnPropertyChanged(); }
    }

    private string? _inventoryNumber;
    public string? InventoryNumber
    {
        get => _inventoryNumber;
        set { _inventoryNumber = value; OnPropertyChanged(); }
    }

    private string? _okofCode;
    public string? OkofCode
    {
        get => _okofCode;
        set { _okofCode = value; OnPropertyChanged(); }
    }

    private int? _depreciationGroup;
    public int? DepreciationGroup
    {
        get => _depreciationGroup;
        set { _depreciationGroup = value; OnPropertyChanged(); }
    }

    private string? _assetType;
    public string? AssetType
    {
        get => _assetType;
        set { _assetType = value; OnPropertyChanged(); }
    }

    private string? _accountNumber;
    public string? AccountNumber
    {
        get => _accountNumber;
        set { _accountNumber = value; OnPropertyChanged(); }
    }

    private DateTime? _accountingAcceptanceDate;
    public DateTime? AccountingAcceptanceDate
    {
        get => _accountingAcceptanceDate;
        set { _accountingAcceptanceDate = value; OnPropertyChanged(); }
    }

    private decimal? _balanceValue;
    public decimal? BalanceValue
    {
        get => _balanceValue;
        set
        {
            _balanceValue = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ResidualValue));
        }
    }

    private decimal? _accumulatedDepreciation;
    public decimal? AccumulatedDepreciation
    {
        get => _accumulatedDepreciation;
        set
        {
            _accumulatedDepreciation = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ResidualValue));
        }
    }

    [NotMapped]
    public decimal? ResidualValue => BalanceValue.HasValue || AccumulatedDepreciation.HasValue
        ? (BalanceValue ?? 0m) - (AccumulatedDepreciation ?? 0m)
        : null;

    private string? _currentDepartment;
    public string? CurrentDepartment
    {
        get => _currentDepartment;
        set { _currentDepartment = value; OnPropertyChanged(); }
    }

    private string? _currentResponsiblePerson;
    public string? CurrentResponsiblePerson
    {
        get => _currentResponsiblePerson;
        set { _currentResponsiblePerson = value; OnPropertyChanged(); }
    }

    public virtual ICollection<EquipmentMovement> Movements { get; set; } = new List<EquipmentMovement>();

    public virtual ICollection<EquipmentRepair> Repairs { get; set; } = new List<EquipmentRepair>();

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
