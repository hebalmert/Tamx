using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class TechJobDTO
{
    public Guid WorkOrderDetailId { get; set; }
    public Guid WorkOrderId { get; set; }
    public WorkOrderDetailStatus Status { get; set; }
    public decimal Quantity { get; set; }
    public string? Instructions { get; set; }
    public TechNameDTO? ServiceClient { get; set; }
    public TechNameDTO? Product { get; set; }
    public TechPersonDTO? Technician { get; set; }
    public TechJobOrderDTO? WorkOrder { get; set; }
}
