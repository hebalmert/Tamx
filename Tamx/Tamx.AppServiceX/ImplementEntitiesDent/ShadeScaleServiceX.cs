using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesDent;

public class ShadeScaleServiceX : IShadeScaleServiceX
{
    private readonly IShadeScaleService _service;

    public ShadeScaleServiceX(IShadeScaleService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<ShadeScale>>> ComboAsync(string username)
    {
        return _service.ComboAsync(username);
    }

    public Task<ActionResponse<IEnumerable<ShadeScale>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<ShadeScale>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<ShadeScale>> AddAsync(ShadeScale model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<ShadeScale>> UpdateAsync(ShadeScale model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
