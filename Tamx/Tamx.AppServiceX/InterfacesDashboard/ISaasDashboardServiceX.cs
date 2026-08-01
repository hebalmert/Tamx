using Tamx.DomainLogic.EntitiesDashboardDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfacesDashboard;

/// <summary>
/// Expone las operaciones del dashboard a la capa de controladores.
/// </summary>
public interface ISaasDashboardServiceX
{
    Task<ActionResponse<SaasDashboardSummaryDto>> GetSummaryAsync();
}
