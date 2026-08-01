using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesGen;

public class ServiceClientServiceX : IServiceClientServiceX
{
    private readonly IServiceClientService _service;

    public ServiceClientServiceX(IServiceClientService service)
    {
        _service = service;
    }

    public async Task<ActionResponse<IEnumerable<ServiceClient>>> ComboAsync(
        Guid categoryId,
        string username)
    {
        return await _service.ComboAsync(categoryId, username);
    }

    public Task<ActionResponse<IEnumerable<ServiceClient>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<ServiceClient>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<ServiceClient>> AddAsync(ServiceClient model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<ServiceClient>> UpdateAsync(ServiceClient model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
