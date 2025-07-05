using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class SuppliesCategory
{
    public int CategoryId { get; set; }

    public string Name { get; set; }

    public virtual ICollection<Supply> Supplies { get; set; } = new List<Supply>();
}
