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
[Route("api/v{version:apiVersion}/workorderpayments")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar,Cachier")]
[ApiController]
public class WorkOrderPaymentsController : ControllerBase
{
    private readonly IWorkOrderPaymentServiceX _service;
    private readonly IStringLocalizer _localizer;

    public WorkOrderPaymentsController(IWorkOrderPaymentServiceX service, IStringLocalizer localizer)
    {
        _service = service;
        _localizer = localizer;
    }

    [HttpGet("{workOrderId:guid}")]
    public async Task<IActionResult> GetAsync(Guid workOrderId)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(workOrderId, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
    }

    [HttpPost]
    public async Task<IActionResult> PostAsync(WorkOrderPayment model)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.AddAsync(model, claims.UserName));
        }
        catch (ApplicationException exception) { return BadRequest(exception.Message); }
        catch (Exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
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
        catch (Exception) { return StatusCode(500, _localizer["Generic_UnexpectedError"].Value); }
    }
}
