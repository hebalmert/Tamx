using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesSoftDTO;

//Una fila del listado de ordenes
public class WorkOrderListDTO
{
    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime DueDate { get; set; }
    public WorkOrderStatus Status { get; set; }
    public WorkOrderPriority Priority { get; set; }
    public decimal Total { get; set; }
    public string Plate { get; set; } = null!;
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string ClientName { get; set; } = null!;
    public bool HasAcceptance { get; set; }
    public bool Signed { get; set; }
}
