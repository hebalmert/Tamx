using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IVehicleServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter);
    Task<ActionResponse<IEnumerable<VehicleListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Vehicle>> GetAsync(Guid id, string username);
    Task<ActionResponse<Vehicle>> AddAsync(Vehicle model, string username);
    Task<ActionResponse<Vehicle>> UpdateAsync(Vehicle model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ActionResponse<PlateCheckDTO>> CheckPlateAsync(string plate, Guid? vehicleId, string username);
}
