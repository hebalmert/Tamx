using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesDent;

public class WorkOrder
{
    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public DateTime? DateCreated { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisterByName { get; set; }

    public Guid ClientId { get; set; }
    public Guid VehicleId { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Received;
    public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Normal;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public decimal Total { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public Client? Client { get; set; }
    public Vehicle? Vehicle { get; set; }
    public ICollection<WorkOrderDetail>? Details { get; set; }
    public ICollection<WorkOrderHistory>? History { get; set; }

    // Suma de horas estimadas de los servicios de la orden (tiempo estimado de terminado para el cliente).
    [NotMapped] public int TotalEstimatedHours { get; set; }
}
