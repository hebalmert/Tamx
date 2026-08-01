using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesDent;

public class WorkOrderDetailTooth
{
    public Guid WorkOrderDetailToothId { get; set; }
    public Guid WorkOrderDetailId { get; set; }

    [Required]
    [MaxLength(5)]
    public string ToothNumber { get; set; } = null!;

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public WorkOrderDetail? WorkOrderDetail { get; set; }
}
