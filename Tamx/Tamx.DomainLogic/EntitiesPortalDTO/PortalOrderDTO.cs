using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class PortalOrderDTO
{
    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime DueDate { get; set; }
    public WorkOrderStatus Status { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Vehicle { get; set; } = string.Empty;
    public decimal Total { get; set; }
}
