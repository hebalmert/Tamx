using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class WorkOrderDetailServiceX : IWorkOrderDetailServiceX
{
    private readonly IWorkOrderDetailService _service;

    public WorkOrderDetailServiceX(IWorkOrderDetailService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<WorkOrderDetail>>> GetAsync(
        Guid workOrderId,
        PaginationDTO pagination,
        string username)
    {
        return _service.GetAsync(workOrderId, pagination, username);
    }

    public Task<ActionResponse<WorkOrderDetail>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<WorkOrderDetailFormDataDTO>> GetFormDataAsync(
        string username,
        Guid? id = null)
    {
        return _service.GetFormDataAsync(username, id);
    }

    public Task<ActionResponse<IEnumerable<IntItemModel>>> GetStatusOptionsAsync(
        Guid id,
        string username)
    {
        return _service.GetStatusOptionsAsync(id, username);
    }

    public Task<ActionResponse<IEnumerable<WorkOrderDetailHistory>>> GetHistoryAsync(
        Guid id,
        string username)
    {
        return _service.GetHistoryAsync(id, username);
    }

    public Task<ActionResponse<WorkOrderDetail>> AddAsync(
        WorkOrderDetail model,
        string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<WorkOrderDetail>> UpdateAsync(
        WorkOrderDetail model,
        string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<WorkOrderDetail>> ChangeStatusAsync(
        WorkOrderDetailStatusUpdateDTO model,
        string username)
    {
        return _service.ChangeStatusAsync(model, username);
    }

    public Task<ActionResponse<IEnumerable<TechJobDTO>>> GetMyJobsAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetMyJobsAsync(pagination, username);
    }

    public Task<ActionResponse<IEnumerable<JobHistoryDTO>>> GetJobHistoryAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetJobHistoryAsync(pagination, username);
    }

    public Task<ActionResponse<WorkOrderBillDTO>> GetBillAsync(Guid workOrderId, string username)
    {
        return _service.GetBillAsync(workOrderId, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
