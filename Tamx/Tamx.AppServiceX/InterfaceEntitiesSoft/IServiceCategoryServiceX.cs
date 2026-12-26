using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IServiceCategoryServiceX
{
    Task<ActionResponse<IEnumerable<ServiceCategory>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<ServiceCategory>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<ServiceCategory>> GetAsync(Guid id, string username);
    Task<ActionResponse<ServiceCategory>> AddAsync(ServiceCategory model, string username);
    Task<ActionResponse<ServiceCategory>> UpdateAsync(ServiceCategory model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);

    Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter);
}
