using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesDent;

public class ProductServiceX : IProductServiceX
{
    private readonly IProductService _service;

    public ProductServiceX(IProductService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<Product>>> ComboAsync(Guid categoryId, string username)
    {
        return _service.ComboAsync(categoryId, username);
    }

    public Task<ActionResponse<IEnumerable<Product>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<Product>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<Product>> AddAsync(Product model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<Product>> UpdateAsync(Product model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
