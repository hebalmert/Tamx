using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacesBilling;

public interface IBillingService
{
    Task<ActionResponse<IEnumerable<Sell>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<Sell>> GetAsync(Guid id, string username);

    Task<ActionResponse<Sell>> CreateFromWorkOrderAsync(
        WorkOrder order,
        User user);
}
