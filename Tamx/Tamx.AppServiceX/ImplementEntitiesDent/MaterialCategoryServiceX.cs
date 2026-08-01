using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesDent;

public class ProductCategoryServiceX : IProductCategoryServiceX
{
    private readonly IProductCategoryService _service;

    public ProductCategoryServiceX(IProductCategoryService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<ProductCategory>>> ComboAsync(string username)
    {
        return _service.ComboAsync(username);
    }

    public Task<ActionResponse<IEnumerable<ProductCategory>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<ProductCategory>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<ProductCategory>> AddAsync(ProductCategory model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<ProductCategory>> UpdateAsync(ProductCategory model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
