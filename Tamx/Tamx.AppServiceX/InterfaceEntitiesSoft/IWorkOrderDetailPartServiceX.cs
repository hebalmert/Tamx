using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderDetailPartServiceX
{
    Task<ActionResponse<PartEditDTO>> GetAsync(Guid id, string username);
    Task<ActionResponse<WorkOrderDetailPart>> AddAsync(WorkOrderDetailPart model, string username);
    Task<ActionResponse<WorkOrderDetailPart>> UpdateAsync(WorkOrderDetailPart model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ProductsAsync(string? filter, string username);
    Task<ActionResponse<PartAvailabilityDTO>> GetAvailabilityAsync(Guid workOrderId, Guid productId, string username);
    Task<ActionResponse<bool>> ChangeQuantityAsync(Guid id, int change, string username);

}
