using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class PortalOrderStepDTO
{
    public DateTime DateCreated { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public WorkOrderDetailStatus Status { get; set; }
}
