using Tamx.AppService.InterfacesBilling;
using Tamx.AppServiceX.InterfaceBilling;
using Tamx.Domain.EntitiesSoftDTO;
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

    public Task<ActionResponse<IEnumerable<SellListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<SellViewDTO>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<byte[]>> GetPdfAsync(Guid id, int offsetMinutes, string username)
    {
        return _service.GetPdfAsync(id, offsetMinutes, username);
    }
}
