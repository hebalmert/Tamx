using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class WorkOrderDetailImageServiceX : IWorkOrderDetailImageServiceX
{
    private readonly IWorkOrderDetailImageService _service;

    public WorkOrderDetailImageServiceX(IWorkOrderDetailImageService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetAsync(Guid workOrderDetailId, WorkOrderImageType imageType, string username)
    {
        return _service.GetAsync(workOrderDetailId, imageType, username);
    }

    public Task<ActionResponse<WorkOrderDetailImage>> AddAsync(WorkOrderDetailImageDTO model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid imageId, string username)
    {
        return _service.DeleteAsync(imageId, username);
    }
}
