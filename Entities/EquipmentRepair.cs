using System;

namespace Registiq.Entities;

public partial class EquipmentRepair
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public DateTime RepairDate { get; set; }

    public string? DocumentName { get; set; }

    public string? DocumentNumber { get; set; }

    public decimal? RepairCost { get; set; }

    public virtual Equipment? Equipment { get; set; }
}