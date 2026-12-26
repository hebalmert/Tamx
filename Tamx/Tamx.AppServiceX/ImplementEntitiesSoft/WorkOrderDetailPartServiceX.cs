using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class WorkOrderDetailPartServiceX : IWorkOrderDetailPartServiceX
{
    private readonly IWorkOrderDetailPartService _service;

    public WorkOrderDetailPartServiceX(IWorkOrderDetailPartService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<WorkOrderDetailPart>>> GetAsync(Guid workOrderDetailId, string username)
    {
        return _service.GetAsync(workOrderDetailId, username);
    }

    public Task<ActionResponse<WorkOrderDetailPart>> AddAsync(WorkOrderDetailPart model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<WorkOrderDetailPart>> UpdateAsync(WorkOrderDetailPart model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
