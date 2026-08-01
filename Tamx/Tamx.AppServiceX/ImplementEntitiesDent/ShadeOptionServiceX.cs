using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesDent;

public class ShadeOptionServiceX : IShadeOptionServiceX
{
    private readonly IShadeOptionService _service;

    public ShadeOptionServiceX(IShadeOptionService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<ShadeOption>>> ComboAsync(Guid scaleId, string username)
    {
        return _service.ComboAsync(scaleId, username);
    }

    public Task<ActionResponse<IEnumerable<ShadeOption>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<ShadeOption>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<ShadeOption>> AddAsync(ShadeOption model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<ShadeOption>> UpdateAsync(ShadeOption model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
