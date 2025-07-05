using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class Supply
{
    public int SuppliesId { get; set; }

    public string? Title { get; set; }

    public int? Amount { get; set; }

    public DateTime? DateLastReceipt { get; set; }

    public int? CategoryId { get; set; }

    public virtual ICollection<Cancellation> Cancellations { get; set; } = new List<Cancellation>();

    public virtual SuppliesCategory? Category { get; set; }
}
