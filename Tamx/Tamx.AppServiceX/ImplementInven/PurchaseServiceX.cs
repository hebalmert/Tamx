using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementInven;

public class PurchaseServiceX : IPurchaseServiceX
{
    private readonly IPurchaseService _service;

    public PurchaseServiceX(IPurchaseService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<Purchase>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Purchase>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Purchase>> AddAsync(Purchase model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<PurchaseDetail>> AddDetailAsync(PurchaseDetail model, string username) => _service.AddDetailAsync(model, username);
    public Task<ActionResponse<Purchase>> CompleteAsync(Guid id, bool updatePrices, string username) => _service.CompleteAsync(id, updatePrices, username);
    public Task<ActionResponse<Purchase>> CancelAsync(Guid id, string username) => _service.CancelAsync(id, username);
}
