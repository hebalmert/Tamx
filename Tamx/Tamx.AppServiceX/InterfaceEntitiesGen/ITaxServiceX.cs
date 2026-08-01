using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesGen;

public interface ITaxServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<Tax>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Tax>> GetAsync(Guid id, string username);
    Task<ActionResponse<Tax>> AddAsync(Tax model, string username);
    Task<ActionResponse<Tax>> UpdateAsync(Tax model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
