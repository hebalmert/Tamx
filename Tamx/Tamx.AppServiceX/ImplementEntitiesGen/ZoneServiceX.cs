using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesGen;

public class ZoneServiceX : IZoneServiceX
{
    private readonly IZoneService _service;

    public ZoneServiceX(IZoneService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<Zone>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<IEnumerable<Zone>>> ComboAsync(int cityId, string username)
    {
        return _service.ComboAsync(cityId, username);
    }

    public Task<ActionResponse<Zone>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<Zone>> AddAsync(Zone model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<Zone>> UpdateAsync(Zone model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
