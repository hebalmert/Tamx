using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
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

    public Task<ActionResponse<IEnumerable<PurchaseListDTO>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Purchase>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Purchase>> AddAsync(Purchase model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<PurchaseDetail>> AddDetailAsync(PurchaseDetail model, string username) => _service.AddDetailAsync(model, username);
    public Task<ActionResponse<Purchase>> CompleteAsync(Guid id, bool updatePrices, string username) => _service.CompleteAsync(id, updatePrices, username);
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> StoragesComboAsync(string username) => _service.StoragesComboAsync(username);
    public Task<ActionResponse<Purchase>> UpdateAsync(Purchase model, string username) => _service.UpdateAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
    public Task<ActionResponse<PurchaseDetail>> UpdateDetailAsync(PurchaseDetail model, string username) => _service.UpdateDetailAsync(model, username);
    public Task<ActionResponse<bool>> DeleteDetailAsync(Guid id, string username) => _service.DeleteDetailAsync(id, username);
}
