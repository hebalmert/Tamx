using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.AppResponses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesDent;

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

    [HttpGet("{workOrderDetailId:guid}")]
    public async Task<IActionResult> GetAsync(Guid workOrderDetailId)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(workOrderDetailId, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message); }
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
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message); }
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
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message); }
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
        catch (Exception exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message); }
    }
}
