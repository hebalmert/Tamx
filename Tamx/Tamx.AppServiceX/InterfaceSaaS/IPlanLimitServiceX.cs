using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceSaaS;

public interface IPlanLimitServiceX
{
    Task<ActionResponse<PlanUsageDTO>> GetUsageAsync(string username);
}
