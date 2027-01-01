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
    public async Task<IActionResult> GetStocksAsync([FromQuery] InventoryFilterDTO pagination)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetStocksAsync(pagination, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovementsAsync([FromQuery] InventoryFilterDTO pagination)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetMovementsAsync(pagination, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummaryAsync([FromQuery] InventoryFilterDTO filter)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetSummaryAsync(filter, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("storagesCombo")]
    public async Task<IActionResult> StoragesComboAsync()
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.StoragesComboAsync(context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("movementTypesCombo")]
    public IActionResult MovementTypesCombo()
    {
        try
        {
            return ResponseHelper.Format(_service.MovementTypesCombo());
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("targetStoragesCombo/{sourceId:guid}")]
    public async Task<IActionResult> TargetStoragesComboAsync(Guid sourceId)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.TargetStoragesComboAsync(sourceId, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("removalStoragesCombo")]
    public async Task<IActionResult> RemovalStoragesComboAsync()
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.RemovalStoragesComboAsync(context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    //El PDF se arma en el momento y no se guarda
    [HttpGet("voucher/{movementId:guid}")]
    public async Task<IActionResult> GetVoucherAsync(Guid movementId, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _service.GetVoucherAsync(movementId, offset, context.UserName);
            if (!response.WasSuccess) return ResponseHelper.Format(response);

            return File(response.Result!, "application/pdf");
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("transfers")]
    public async Task<IActionResult> GetTransfersAsync([FromQuery] InventoryFilterDTO pagination)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetTransfersAsync(pagination, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("removals")]
    public async Task<IActionResult> GetRemovalsAsync([FromQuery] InventoryFilterDTO pagination)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetRemovalsAsync(pagination, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("stockProducts/{storageId:guid}")]
    public async Task<IActionResult> StockProductsComboAsync(Guid storageId, [FromQuery] string? filter)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.StockProductsComboAsync(storageId, filter, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpPost("transfer")]
    public async Task<IActionResult> TransferAsync([FromBody] InventoryTransferDTO model)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _commands.TransferAsync(model, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpPost("writeoff")]
    public async Task<IActionResult> WriteOffAsync([FromBody] InventoryWriteOffDTO model)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _commands.WriteOffAsync(model, context.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }
}
