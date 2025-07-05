using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Registiq.Entities;

public partial class Repair : INotifyPropertyChanged
{
    private int _requestId;
    public int RequestId 
    { 
        get => _requestId; 
        set 
        { 
            _requestId = value; 
            OnPropertyChanged(); 
        } 
    }

    private int? _inventoryNumber;
    public int? InventoryNumber 
    { 
        get => _inventoryNumber; 
        set 
        { 
            _inventoryNumber = value; 
            OnPropertyChanged(); 
        } 
    }

    private DateTime? _dateRequest;
    public DateTime? DateRequest 
    { 
        get => _dateRequest; 
        set 
        { 
            _dateRequest = value; 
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

    private Inventory? _inventoryNumberNavigation;
    public virtual Inventory? InventoryNumberNavigation 
    { 
        get => _inventoryNumberNavigation; 
        set 
        { 
            _inventoryNumberNavigation = value; 
            OnPropertyChanged(); 
        } 
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
