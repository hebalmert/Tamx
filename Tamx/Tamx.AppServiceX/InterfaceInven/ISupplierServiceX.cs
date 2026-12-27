using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceInven;

public interface ISupplierServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<SupplierListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Supplier>> GetAsync(Guid id, string username);
    Task<ActionResponse<Supplier>> AddAsync(Supplier model, string username);
    Task<ActionResponse<Supplier>> UpdateAsync(Supplier model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
