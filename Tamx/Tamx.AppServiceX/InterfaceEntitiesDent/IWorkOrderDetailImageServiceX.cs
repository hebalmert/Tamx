using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesDent;

public interface IWorkOrderDetailImageServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetAsync(Guid workOrderDetailId, WorkOrderImageType imageType, string username);
    Task<ActionResponse<WorkOrderDetailImage>> AddAsync(WorkOrderDetailImageDTO model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid imageId, string username);
}
