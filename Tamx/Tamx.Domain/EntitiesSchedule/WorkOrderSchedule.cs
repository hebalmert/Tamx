using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesSchedule;

public class WorkOrderSchedule
{
    public Guid WorkOrderScheduleId { get; set; }
    public Guid WorkOrderId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = null!;

    public DateTime DateFromUtc { get; set; }
    public DateTime DateEndUtc { get; set; }
    public WorkOrderStatus Status { get; set; }
    public DateTime DateCreatedUtc { get; set; }
    public DateTime? LastModifiedUtc { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? UserByName { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }
    public WorkOrder? WorkOrder { get; set; }
}
