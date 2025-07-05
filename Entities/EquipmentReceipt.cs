using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class EquipmentReceipt
{
    public int ReceiptId { get; set; }

    public int? ItemId { get; set; }

    public int? Amount { get; set; }

    public double? Price { get; set; }

    public DateTime? DateReceipt { get; set; }

    public string? Supplier { get; set; }

    public string? Note { get; set; }

    public virtual Equipment? Item { get; set; }
}
