using Tamx.Domain.EntitiesInvenDTO;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceInven;

public interface IProductStorageServiceX
{
    Task<ActionResponse<IEnumerable<ProductStorageListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<ProductStorage>> GetAsync(Guid id, string username);
    Task<ActionResponse<IEnumerable<ProductStorage>>> ComboAsync(string username);
    Task<ActionResponse<ProductStorage>> AddAsync(ProductStorage model, string username);
    Task<ActionResponse<ProductStorage>> UpdateAsync(ProductStorage model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
