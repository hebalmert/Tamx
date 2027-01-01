using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfaceSaaS;

public interface IPlanLimitService
{
    Task<bool> VehiclesFullAsync(int corporationId);

    Task<bool> WorkshopsFullAsync(int corporationId);

    Task<ActionResponse<PlanUsageDTO>> GetUsageAsync(string username);
}
