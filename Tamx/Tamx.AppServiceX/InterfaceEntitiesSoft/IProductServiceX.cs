using Tamx.DomainLogic.ItemsGeneric;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IProductServiceX
{
    Task<ActionResponse<IEnumerable<Product>>> ComboAsync(Guid categoryId, string username);
    Task<ActionResponse<IEnumerable<Product>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Product>> GetAsync(Guid id, string username);
    Task<ActionResponse<Product>> AddAsync(Product model, string username);
    Task<ActionResponse<Product>> UpdateAsync(Product model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);

    Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter);
}
