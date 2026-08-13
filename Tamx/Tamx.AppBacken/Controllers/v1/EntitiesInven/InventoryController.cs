using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInvenDTO;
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
    private readonly IInventoryCommandServiceX _commands;
    private readonly IStringLocalizer _localizer;

    public InventoryController(IInventoryQueryServiceX service, IInventoryCommandServiceX commands, IStringLocalizer localizer)
    {
        _service = service;
        _commands = commands;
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

    [HttpPost("transfer")]
    public async Task<IActionResult> TransferAsync([FromBody] InventoryTransferDTO model)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _commands.TransferAsync(model, context.UserName));
    }

    [HttpPost("writeoff")]
    public async Task<IActionResult> WriteOffAsync([FromBody] InventoryWriteOffDTO model)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _commands.WriteOffAsync(model, context.UserName));
    }
}
