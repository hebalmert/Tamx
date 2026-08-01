using Tamx.AppService.InterfacesDashboard;
using Tamx.AppServiceX.InterfacesDashboard;
using Tamx.DomainLogic.EntitiesDashboardDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementDashboard;

/// <summary>
/// Mantiene la capa de orquestacion entre el controlador y el servicio del dashboard.
/// </summary>
public class SaasDashboardServiceX : ISaasDashboardServiceX
{
    private readonly ISaasDashboardService _dashboardService;

    public SaasDashboardServiceX(ISaasDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<ActionResponse<SaasDashboardSummaryDto>> GetSummaryAsync() =>
        await _dashboardService.GetSummaryAsync();
}
