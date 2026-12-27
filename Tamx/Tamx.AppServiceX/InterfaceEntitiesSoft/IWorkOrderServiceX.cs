using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<WorkOrder>> GetAsync(Guid id, string username);
    Task<ActionResponse<WorkOrderFormDataDTO>> GetFormDataAsync(string username, Guid? id = null);
    Task<ActionResponse<IEnumerable<IntItemModel>>> GetStatusOptionsAsync(Guid id, string username);
    Task<ActionResponse<IEnumerable<WorkOrderHistory>>> GetHistoryAsync(Guid id, string username);
    Task<ActionResponse<WorkOrder>> AddAsync(WorkOrder model, string username);
    Task<ActionResponse<WorkOrder>> UpdateAsync(WorkOrder model, string username);
    Task<ActionResponse<WorkOrder>> ChangeStatusAsync(WorkOrderStatusUpdateDTO model, string username);
    Task<ActionResponse<WorkOrder>> CloseAsync(Guid id, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> VehicleComboAsync(string? filter, string username);
    Task<ActionResponse<VehicleReceptionDTO>> GetReceptionAsync(Guid vehicleId, Guid? orderId, string username);
}
