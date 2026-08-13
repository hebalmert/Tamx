using Tamx.AppService.InterfacePersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.Domain.EntitiesDent;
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

    public Task<ActionResponse<IEnumerable<WorkOrder>>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username)
    {
        return _service.GetAsync(vehicleId, pagination, username);
    }
}
