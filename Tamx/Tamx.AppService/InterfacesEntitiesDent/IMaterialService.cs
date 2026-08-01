using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacesEntitiesDent;

public interface IProductService
{
    Task<ActionResponse<IEnumerable<Product>>> ComboAsync(Guid categoryId, string username);
    Task<ActionResponse<IEnumerable<Product>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Product>> GetAsync(Guid id, string username);
    Task<ActionResponse<Product>> AddAsync(Product model, string username);
    Task<ActionResponse<Product>> UpdateAsync(Product model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
