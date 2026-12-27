using Tamx.AppService.InterfacePersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPersonas;

public class VehicleServiceX : IVehicleServiceX
{
    private readonly IVehicleService _service;
    public VehicleServiceX(IVehicleService service) => _service = service;
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter) => _service.ComboAsync(username, filter);
    public Task<ActionResponse<IEnumerable<VehicleListDTO>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Vehicle>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Vehicle>> AddAsync(Vehicle model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<Vehicle>> UpdateAsync(Vehicle model, string username) => _service.UpdateAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
    public Task<ActionResponse<PlateCheckDTO>> CheckPlateAsync(string plate, Guid? vehicleId, string username) => _service.CheckPlateAsync(plate, vehicleId, username);
}
