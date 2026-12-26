using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesEntitiesSoft;

public interface IWorkOrderDetailImageService
{
    Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetAsync(Guid workOrderDetailId, WorkOrderImageType imageType, string username);
    Task<ActionResponse<WorkOrderDetailImage>> AddAsync(WorkOrderDetailImageDTO model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid imageId, string username);
}
