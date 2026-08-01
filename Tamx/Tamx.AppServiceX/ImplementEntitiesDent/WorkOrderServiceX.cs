using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesDent;

public class WorkOrderServiceX : IWorkOrderServiceX
{
    private readonly IWorkOrderService _service;

    public WorkOrderServiceX(IWorkOrderService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<WorkOrder>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<WorkOrder>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<WorkOrderFormDataDTO>> GetFormDataAsync(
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

    public Task<ActionResponse<IEnumerable<WorkOrderHistory>>> GetHistoryAsync(
        Guid id,
        string username)
    {
        return _service.GetHistoryAsync(id, username);
    }

    public Task<ActionResponse<WorkOrder>> AddAsync(WorkOrder model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<WorkOrder>> UpdateAsync(WorkOrder model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<WorkOrder>> ChangeStatusAsync(
        WorkOrderStatusUpdateDTO model,
        string username)
    {
        return _service.ChangeStatusAsync(model, username);
    }

    public Task<ActionResponse<WorkOrder>> ReceiveAsync(Guid id, string username)
    {
        return _service.ReceiveAsync(id, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
