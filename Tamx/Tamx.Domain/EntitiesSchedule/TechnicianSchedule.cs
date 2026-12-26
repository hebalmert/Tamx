using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesSchedule;

public class TechnicianSchedule
{
    public Guid TechnicianScheduleId { get; set; }
    public Guid WorkOrderDetailId { get; set; }
    public Guid TechnicianId { get; set; }

    [MaxLength(250)]
    public string Title { get; set; } = null!;

    public DateTime DateFromUtc { get; set; }
    public DateTime DateEndUtc { get; set; }
    public WorkOrderDetailStatus Status { get; set; }
    public DateTime DateCreatedUtc { get; set; }
    public DateTime? LastModifiedUtc { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? UserByName { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }
    public WorkOrderDetail? WorkOrderDetail { get; set; }
    public Technician? Technician { get; set; }
}
