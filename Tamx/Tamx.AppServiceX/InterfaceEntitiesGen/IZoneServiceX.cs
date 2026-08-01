using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesGen;

public interface IZoneServiceX
{
    Task<ActionResponse<IEnumerable<Zone>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<IEnumerable<Zone>>> ComboAsync(int cityId, string username);
    Task<ActionResponse<Zone>> GetAsync(Guid id, string username);
    Task<ActionResponse<Zone>> AddAsync(Zone model, string username);
    Task<ActionResponse<Zone>> UpdateAsync(Zone model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
