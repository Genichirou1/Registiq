using System;

namespace Registiq.Entities;

public partial class EquipmentMovement
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public DateTime MovementDate { get; set; }

    public string? DocumentName { get; set; }

    public string? DocumentNumber { get; set; }

    public string? Department { get; set; }

    public string? ResponsiblePerson { get; set; }

    public virtual Equipment? Equipment { get; set; }
}