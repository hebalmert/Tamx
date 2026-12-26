using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesSoftDTO;

public class WorkOrderDetailStatusUpdateDTO
{
    public Guid WorkOrderDetailId { get; set; }
    public WorkOrderDetailStatus Status { get; set; }
    public string? Comment { get; set; }
}
