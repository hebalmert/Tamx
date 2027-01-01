using Tamx.AppService.InterfaceSaaS;
using Tamx.AppServiceX.InterfaceSaaS;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementSaaS;

public class PlanLimitServiceX : IPlanLimitServiceX
{
    private readonly IPlanLimitService _service;

    public PlanLimitServiceX(IPlanLimitService service)
    {
        _service = service;
    }

    public async Task<ActionResponse<PlanUsageDTO>> GetUsageAsync(string username) => await _service.GetUsageAsync(username);
}
