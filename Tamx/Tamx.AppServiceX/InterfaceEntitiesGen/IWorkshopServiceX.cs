using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesGenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesGen;

public interface IWorkshopServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<WorkshopListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Workshop>> GetAsync(Guid id, string username);
    Task<ActionResponse<Workshop>> AddAsync(Workshop model, string username);
    Task<ActionResponse<Workshop>> UpdateAsync(Workshop model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ActionResponse<WorkshopSessionDTO>> GetSessionAsync(string username);
    Task<ActionResponse<bool>> SetCurrentAsync(Guid id, string username);
}
