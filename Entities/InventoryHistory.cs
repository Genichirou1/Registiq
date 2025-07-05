using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class InventoryHistory
{
    public int HistoryId { get; set; }

    public int? InventoryNumber { get; set; }

    public int? EmployerId { get; set; }

    public DateTime? DateChange { get; set; }

    public string? Action { get; set; }

    public string? Note { get; set; }

    public virtual Employer? Employer { get; set; }

    public virtual Inventory? InventoryNumberNavigation { get; set; }
}
