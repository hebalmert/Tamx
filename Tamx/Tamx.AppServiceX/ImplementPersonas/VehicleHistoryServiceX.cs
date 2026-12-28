using Tamx.AppService.InterfacePersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPersonas;

public class VehicleHistoryServiceX : IVehicleHistoryServiceX
{
    private readonly IVehicleHistoryService _service;

    public VehicleHistoryServiceX(IVehicleHistoryService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string? filter, string username)
    {
        return _service.SearchAsync(filter, username);
    }

    public Task<ActionResponse<VehicleHistoryDTO>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username)
    {
        return _service.GetAsync(vehicleId, pagination, username);
    }
}
