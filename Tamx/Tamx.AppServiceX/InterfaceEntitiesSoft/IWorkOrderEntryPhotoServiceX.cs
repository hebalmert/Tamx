using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderEntryPhotoServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderEntryPhotoDTO>>> GetAsync(Guid workOrderId, string username);
    Task<ActionResponse<bool>> AddAsync(WorkOrderEntryPhotoDTO model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
