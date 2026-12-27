using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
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

    public Task<ActionResponse<PartEditDTO>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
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

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ProductsAsync(string? filter, string username)
    {
        return _service.ProductsAsync(filter, username);
    }

    public Task<ActionResponse<PartAvailabilityDTO>> GetAvailabilityAsync(Guid workOrderId, Guid productId, string username)
    {
        return _service.GetAvailabilityAsync(workOrderId, productId, username);
    }

    public Task<ActionResponse<bool>> ChangeQuantityAsync(Guid id, int change, string username)
    {
        return _service.ChangeQuantityAsync(id, change, username);
    }

}
