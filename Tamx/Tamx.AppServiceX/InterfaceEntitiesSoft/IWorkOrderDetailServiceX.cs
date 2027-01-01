using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderDetailServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderDetail>>> GetAsync(
        Guid workOrderId,
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<WorkOrderDetail>> GetAsync(Guid id, string username);

    Task<ActionResponse<WorkOrderDetailFormDataDTO>> GetFormDataAsync(
        string username,
        Guid? id = null);

    Task<ActionResponse<IEnumerable<IntItemModel>>> GetStatusOptionsAsync(
        Guid id,
        string username);

    Task<ActionResponse<IEnumerable<WorkOrderDetailHistory>>> GetHistoryAsync(
        Guid id,
        string username);

    Task<ActionResponse<WorkOrderDetail>> AddAsync(
        WorkOrderDetail model,
        string username);

    Task<ActionResponse<WorkOrderDetail>> UpdateAsync(
        WorkOrderDetail model,
        string username);

    Task<ActionResponse<WorkOrderDetail>> ChangeStatusAsync(
        WorkOrderDetailStatusUpdateDTO model,
        string username);

    Task<ActionResponse<IEnumerable<TechJobDTO>>> GetMyJobsAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<IEnumerable<JobHistoryDTO>>> GetJobHistoryAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<WorkOrderBillDTO>> GetBillAsync(Guid workOrderId, string username);

    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
