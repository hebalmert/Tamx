using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.AppResponses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesSoft;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/workorderdetailparts")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class WorkOrderDetailPartsController : ControllerBase
{
    private readonly IWorkOrderDetailPartServiceX _service;
    private readonly IStringLocalizer _localizer;

    public WorkOrderDetailPartsController(IWorkOrderDetailPartServiceX service, IStringLocalizer localizer)
    {
        _service = service;
        _localizer = localizer;
    }

    [HttpGet("products")]
    public async Task<IActionResult> ProductsAsync([FromQuery] string? filter)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.ProductsAsync(filter, claims.UserName));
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

    [HttpGet("availability/{workOrderId:guid}/{productId:guid}")]
    public async Task<IActionResult> AvailabilityAsync(Guid workOrderId, Guid productId)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAvailabilityAsync(workOrderId, productId, claims.UserName));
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

    [HttpPut("quantity/{id:guid}/{change:int}")]
    public async Task<IActionResult> QuantityAsync(Guid id, int change)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.ChangeQuantityAsync(id, change, claims.UserName));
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(id, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
    }

    [HttpPost]
    public async Task<IActionResult> PostAsync(WorkOrderDetailPart model)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.AddAsync(model, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
    }

    [HttpPut]
    public async Task<IActionResult> PutAsync(WorkOrderDetailPart model)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.UpdateAsync(model, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.DeleteAsync(id, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
    }
}
