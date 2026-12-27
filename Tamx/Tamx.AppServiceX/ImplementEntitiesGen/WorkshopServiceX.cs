using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesGenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesGen;

public class WorkshopServiceX : IWorkshopServiceX
{
    private readonly IWorkshopService _service;
    public WorkshopServiceX(IWorkshopService service) => _service = service;
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username) => _service.ComboAsync(username);
    public Task<ActionResponse<IEnumerable<WorkshopListDTO>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Workshop>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Workshop>> AddAsync(Workshop model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<Workshop>> UpdateAsync(Workshop model, string username) => _service.UpdateAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
    public Task<ActionResponse<WorkshopSessionDTO>> GetSessionAsync(string username) => _service.GetSessionAsync(username);
    public Task<ActionResponse<bool>> SetCurrentAsync(Guid id, string username) => _service.SetCurrentAsync(id, username);
}
