using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesDent;

public interface IShadeOptionServiceX
{
    Task<ActionResponse<IEnumerable<ShadeOption>>> ComboAsync(Guid scaleId, string username);
    Task<ActionResponse<IEnumerable<ShadeOption>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<ShadeOption>> GetAsync(Guid id, string username);
    Task<ActionResponse<ShadeOption>> AddAsync(ShadeOption model, string username);
    Task<ActionResponse<ShadeOption>> UpdateAsync(ShadeOption model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
