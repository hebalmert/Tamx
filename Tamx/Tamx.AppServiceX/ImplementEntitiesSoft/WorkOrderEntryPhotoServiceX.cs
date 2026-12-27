using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class WorkOrderEntryPhotoServiceX : IWorkOrderEntryPhotoServiceX
{
    private readonly IWorkOrderEntryPhotoService _service;

    public WorkOrderEntryPhotoServiceX(IWorkOrderEntryPhotoService service) => _service = service;

    public Task<ActionResponse<IEnumerable<WorkOrderEntryPhotoDTO>>> GetAsync(Guid workOrderId, string username) => _service.GetAsync(workOrderId, username);
    public Task<ActionResponse<bool>> AddAsync(WorkOrderEntryPhotoDTO model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
}
