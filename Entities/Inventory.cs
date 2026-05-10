using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Registiq.Entities;

public partial class Inventory : INotifyPropertyChanged
{
    private int _inventoryNumber;
    public int InventoryNumber 
    { 
        get => _inventoryNumber; 
        set 
        { 
            _inventoryNumber = value; 
            OnPropertyChanged(); 
        } 
    }

    private int? _itemId;
    public int? ItemId 
    { 
        get => _itemId; 
        set 
        { 
            _itemId = value; 
            OnPropertyChanged(); 
        } 
    }

    private string? _status;
    public string? Status 
    { 
        get => _status; 
        set 
        { 
            _status = value; 
            OnPropertyChanged(); 
        } 
    }

    private int? _employerId;
    public int? EmployerId 
    { 
        get => _employerId; 
        set 
        { 
            _employerId = value; 
            OnPropertyChanged(); 
        } 
    }

    private DateTime? _dateDebiting;
    public DateTime? DateDebiting 
    { 
        get => _dateDebiting; 
        set 
        { 
            _dateDebiting = value; 
            OnPropertyChanged(); 
        } 
    }

    private string? _note;
    public string? Note 
    { 
        get => _note; 
        set 
        { 
            _note = value; 
            OnPropertyChanged(); 
        } 
    }

    private string? _disposalReason;
    public string? DisposalReason
    {
        get => _disposalReason;
        set
        {
            _disposalReason = value;
            OnPropertyChanged();
        }
    }

    private Employer? _employer;
    public virtual Employer? Employer 
    { 
        get => _employer; 
        set 
        { 
            _employer = value; 
            OnPropertyChanged(); 
        } 
    }

    private ICollection<InventoryHistory> _inventoryHistories = new List<InventoryHistory>();
    public virtual ICollection<InventoryHistory> InventoryHistories 
    { 
        get => _inventoryHistories; 
        set 
        { 
            _inventoryHistories = value; 
            OnPropertyChanged(); 
        } 
    }

    private Equipment? _item;
    public virtual Equipment? Item 
    { 
        get => _item; 
        set 
        { 
            _item = value; 
            OnPropertyChanged(); 
        } 
    }

    private ICollection<Repair> _repairs = new List<Repair>();
    public virtual ICollection<Repair> Repairs 
    { 
        get => _repairs; 
        set 
        { 
            _repairs = value; 
            OnPropertyChanged(); 
        } 
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
