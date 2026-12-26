using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceInven;

public interface IPurchaseServiceX
{
    Task<ActionResponse<IEnumerable<Purchase>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Purchase>> GetAsync(Guid id, string username);
    Task<ActionResponse<Purchase>> AddAsync(Purchase model, string username);
    Task<ActionResponse<PurchaseDetail>> AddDetailAsync(PurchaseDetail model, string username);
    Task<ActionResponse<Purchase>> CompleteAsync(Guid id, bool updatePrices, string username);
    Task<ActionResponse<Purchase>> CancelAsync(Guid id, string username);
}
