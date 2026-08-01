using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesDent;

public interface IShadeScaleServiceX
{
    Task<ActionResponse<IEnumerable<ShadeScale>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<ShadeScale>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<ShadeScale>> GetAsync(Guid id, string username);
    Task<ActionResponse<ShadeScale>> AddAsync(ShadeScale model, string username);
    Task<ActionResponse<ShadeScale>> UpdateAsync(ShadeScale model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
