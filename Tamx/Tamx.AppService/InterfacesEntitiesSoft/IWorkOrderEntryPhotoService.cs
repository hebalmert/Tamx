using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesEntitiesSoft;

public interface IWorkOrderEntryPhotoService
{
    Task<ActionResponse<IEnumerable<WorkOrderEntryPhotoDTO>>> GetAsync(Guid workOrderId, string username);
    Task<ActionResponse<bool>> AddAsync(WorkOrderEntryPhotoDTO model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
