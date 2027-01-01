using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class PortalOrderDetailDTO
{
    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime DueDate { get; set; }
    public WorkOrderStatus Status { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Vehicle { get; set; } = string.Empty;
    public int TotalEstimatedHours { get; set; }
    public decimal SubTotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public List<PortalOrderLineDTO> Lines { get; set; } = new();
    public List<PortalOrderStepDTO> Steps { get; set; } = new();
}
