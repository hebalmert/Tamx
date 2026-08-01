using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesDent;

public class WorkOrderDetailHistory
{
    public Guid WorkOrderDetailHistoryId { get; set; }
    public Guid WorkOrderDetailId { get; set; }
    public WorkOrderDetailStatus Status { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    public DateTime DateCreated { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? UserByName { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public WorkOrderDetail? WorkOrderDetail { get; set; }
}
