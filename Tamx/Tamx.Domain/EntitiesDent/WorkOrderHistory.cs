using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesDent;

public class WorkOrderHistory
{
    public Guid WorkOrderHistoryId { get; set; }
    public Guid WorkOrderId { get; set; }
    public WorkOrderStatus Status { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    public DateTime DateCreated { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? UserByName { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public WorkOrder? WorkOrder { get; set; }
}
