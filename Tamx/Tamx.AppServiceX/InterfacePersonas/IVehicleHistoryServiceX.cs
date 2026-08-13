using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IVehicleHistoryServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrder>>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username);
}
