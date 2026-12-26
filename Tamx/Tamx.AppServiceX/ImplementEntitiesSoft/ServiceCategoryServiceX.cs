using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class ServiceCategoryServiceX : IServiceCategoryServiceX
{
    private readonly IServiceCategoryService _service;

    public ServiceCategoryServiceX(IServiceCategoryService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<ServiceCategory>>> ComboAsync(string username)
    {
        return _service.ComboAsync(username);
    }

    public Task<ActionResponse<IEnumerable<ServiceCategory>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<ServiceCategory>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<ServiceCategory>> AddAsync(ServiceCategory model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<ServiceCategory>> UpdateAsync(ServiceCategory model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter)
    {
        return _service.SearchAsync(username, filter);
    }
}
