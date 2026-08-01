using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesDentDTO;

public class WorkOrderStatusUpdateDTO
{
    public Guid WorkOrderId { get; set; }
    public WorkOrderStatus Status { get; set; }
    public string? Comment { get; set; }
}
