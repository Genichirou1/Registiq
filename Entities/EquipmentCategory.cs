using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class EquipmentCategory
{
    public int CategoryId { get; set; }

    public string Name { get; set; }

    public virtual ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
}
