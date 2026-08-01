using Tamx.Domain.EntitiesBilling;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceBilling;

public interface IBillingServiceX
{
    Task<ActionResponse<IEnumerable<Sell>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<Sell>> GetAsync(Guid id, string username);
}
