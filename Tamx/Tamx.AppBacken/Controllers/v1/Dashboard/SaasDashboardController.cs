using Asp.Versioning;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacesDashboard;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.Dashboard;

/// <summary>
/// Proporciona los indicadores generales de administracion del SaaS.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/saas-dashboard")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
[ApiController]
public class SaasDashboardController : ControllerBase
{
    private readonly ISaasDashboardServiceX _dashboardService;
    private readonly IStringLocalizer _localizer;

    public SaasDashboardController(ISaasDashboardServiceX dashboardService, IStringLocalizer localizer)
    {
        _dashboardService = dashboardService;
        _localizer = localizer;
    }

    /// <summary>
    /// Obtiene el resumen de corporaciones que utiliza el dashboard administrativo.
    /// </summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummaryAsync()
    {
        try
        {
            var response = await _dashboardService.GetSummaryAsync();
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + ex.Message);
        }
    }
}
