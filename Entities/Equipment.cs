using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class Equipment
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
}
