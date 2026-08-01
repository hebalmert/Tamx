using Tamx.AppService.InterfacesBilling;
using Tamx.AppServiceX.InterfaceBilling;
using Tamx.Domain.EntitiesBilling;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementBilling;

public class BillingServiceX : IBillingServiceX
{
    private readonly IBillingService _service;

    public BillingServiceX(IBillingService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<Sell>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<Sell>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }
}
