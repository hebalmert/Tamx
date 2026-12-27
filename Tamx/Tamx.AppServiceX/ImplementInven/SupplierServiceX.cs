using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementInven;

public class SupplierServiceX : ISupplierServiceX
{
    private readonly ISupplierService _service;

    public SupplierServiceX(ISupplierService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username) => _service.ComboAsync(username);
    public Task<ActionResponse<IEnumerable<SupplierListDTO>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Supplier>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Supplier>> AddAsync(Supplier model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<Supplier>> UpdateAsync(Supplier model, string username) => _service.UpdateAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
}
