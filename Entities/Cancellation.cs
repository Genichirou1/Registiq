using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class Cancellation
{
    public int CancellationId { get; set; }

    public int? SuppliesId { get; set; }

    public int? Amount { get; set; }

    public DateTime? DateCancellation { get; set; }

    public string? Note { get; set; }

    public virtual Supply? Supplies { get; set; }
}
