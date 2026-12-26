using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderDetailPartServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderDetailPart>>> GetAsync(Guid workOrderDetailId, string username);
    Task<ActionResponse<WorkOrderDetailPart>> AddAsync(WorkOrderDetailPart model, string username);
    Task<ActionResponse<WorkOrderDetailPart>> UpdateAsync(WorkOrderDetailPart model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
