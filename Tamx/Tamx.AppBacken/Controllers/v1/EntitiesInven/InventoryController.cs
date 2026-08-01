using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesInven;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/inventory")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class InventoryController : ControllerBase
{
    private readonly IInventoryQueryServiceX _service;
    private readonly IStringLocalizer _localizer;

    public InventoryController(IInventoryQueryServiceX service, IStringLocalizer localizer)
    {
        _service = service;
        _localizer = localizer;
    }

    [HttpGet("stocks")]
    public async Task<IActionResult> GetStocksAsync([FromQuery] PaginationDTO pagination)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.GetStocksAsync(pagination, context.UserName));
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovementsAsync([FromQuery] PaginationDTO pagination)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.GetMovementsAsync(pagination, context.UserName));
    }
}
