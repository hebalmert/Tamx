using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceTechnical;
using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.AppResponses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesTechnical;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/tecPaymentConfigs")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class TecPaymentConfigsController : ControllerBase
{
    private readonly ITecPaymentConfigServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public TecPaymentConfigsController(ITecPaymentConfigServiceX unitOfWork, IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet("technician/{technicianId:guid}")]
    public async Task<IActionResult> GetByTechnicianAsync(Guid technicianId)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.GetByTechnicianAsync(technicianId, userClaimsInfo.UserName);
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> PostAsync(TecPaymentConfig model)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.AddAsync(model, userClaimsInfo.UserName);
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpPut]
    public async Task<IActionResult> PutAsync(TecPaymentConfig model)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.UpdateAsync(model, userClaimsInfo.UserName);
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }
}
