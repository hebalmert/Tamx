using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceInven;

public interface IPurchaseServiceX
{
    Task<ActionResponse<IEnumerable<PurchaseListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Purchase>> GetAsync(Guid id, string username);
    Task<ActionResponse<Purchase>> AddAsync(Purchase model, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> StoragesComboAsync(string username);
    Task<ActionResponse<Purchase>> UpdateAsync(Purchase model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ActionResponse<PurchaseDetail>> AddDetailAsync(PurchaseDetail model, string username);
    Task<ActionResponse<PurchaseDetail>> UpdateDetailAsync(PurchaseDetail model, string username);
    Task<ActionResponse<bool>> DeleteDetailAsync(Guid id, string username);
    Task<ActionResponse<Purchase>> CompleteAsync(Guid id, bool updatePrices, string username);
}
