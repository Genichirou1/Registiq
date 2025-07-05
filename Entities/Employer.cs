using System;
using System.Collections.Generic;
using System.Linq;

namespace Registiq.Entities;

public partial class Employer
{
    public int EmployerId { get; set; }

    public string? FullName { get; set; }

    public string? Gender { get; set; }

    public string? Post { get; set; }

    public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();

    public virtual ICollection<InventoryHistory> InventoryHistories { get; set; } = new List<InventoryHistory>();

    public double MaterialResponsibilityValue => Inventories
        .Where(i => i.Item?.Price.HasValue == true)
        .Sum(i => i.Item.Price.Value);
}
