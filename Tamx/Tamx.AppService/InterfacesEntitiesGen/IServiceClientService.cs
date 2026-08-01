using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacesEntitiesGen;

public interface IServiceClientService
{
    Task<ActionResponse<IEnumerable<ServiceClient>>> ComboAsync(Guid categoryId, string username);
    Task<ActionResponse<IEnumerable<ServiceClient>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<ServiceClient>> GetAsync(Guid id, string username);
    Task<ActionResponse<ServiceClient>> AddAsync(ServiceClient model, string username);
    Task<ActionResponse<ServiceClient>> UpdateAsync(ServiceClient model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
