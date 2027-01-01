using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class PortalOrderLineDTO
{
    public Guid? WorkOrderDetailId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsPart { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public WorkOrderDetailStatus Status { get; set; }
}
