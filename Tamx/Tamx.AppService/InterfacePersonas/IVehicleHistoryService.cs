using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacePersonas;

public interface IVehicleHistoryService
{
    Task<ActionResponse<IEnumerable<WorkOrder>>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username);
}
