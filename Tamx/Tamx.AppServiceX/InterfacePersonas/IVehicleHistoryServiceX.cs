using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IVehicleHistoryServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string? filter, string username);

    Task<ActionResponse<VehicleHistoryDTO>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username);
}
