using Tamx.Domain.EntitiesInvenDTO;
using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementInven;

public class ProductStorageServiceX : IProductStorageServiceX
{
    private readonly IProductStorageService _service;
    public ProductStorageServiceX(IProductStorageService service) => _service = service;
    public Task<ActionResponse<IEnumerable<ProductStorageListDTO>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<ProductStorage>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<IEnumerable<ProductStorage>>> ComboAsync(string username) => _service.ComboAsync(username);
    public Task<ActionResponse<ProductStorage>> AddAsync(ProductStorage model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<ProductStorage>> UpdateAsync(ProductStorage model, string username) => _service.UpdateAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
}
