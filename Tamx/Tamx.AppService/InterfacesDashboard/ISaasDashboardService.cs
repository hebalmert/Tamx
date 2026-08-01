using Tamx.DomainLogic.EntitiesDashboardDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesDashboard;

/// <summary>
/// Define las consultas necesarias para construir el dashboard administrativo del SaaS.
/// </summary>
public interface ISaasDashboardService
{
    Task<ActionResponse<SaasDashboardSummaryDto>> GetSummaryAsync();
}
