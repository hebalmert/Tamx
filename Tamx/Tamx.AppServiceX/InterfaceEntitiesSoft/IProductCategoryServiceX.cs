using Tamx.DomainLogic.ItemsGeneric;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IProductCategoryServiceX
{
    Task<ActionResponse<IEnumerable<ProductCategory>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<ProductCategory>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<ProductCategory>> GetAsync(Guid id, string username);
    Task<ActionResponse<ProductCategory>> AddAsync(ProductCategory model, string username);
    Task<ActionResponse<ProductCategory>> UpdateAsync(ProductCategory model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);

    Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter);
}
