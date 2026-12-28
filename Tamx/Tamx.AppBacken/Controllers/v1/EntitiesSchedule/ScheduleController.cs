using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceSchedule;
using Tamx.DomainLogic.AppResponses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBacken.Controllers.v1.EntitiesSchedule;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/schedule")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Administrator,Auxiliar,Technician,Client")]
[ApiController]
public class ScheduleController : ControllerBase
{
    private readonly IScheduleServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public ScheduleController(
        IScheduleServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet("technician-options")]
    [Authorize(Roles = "Administrator,Auxiliar,Technician")]
    public async Task<IActionResult> GetTechnicianOptionsAsync([FromQuery] bool all = false)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetTechnicianOptionsAsync(
                userClaimsInfo.UserName,
                all);

            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(
                500,
                _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("workorders")]
    [Authorize(Roles = "Administrator,Auxiliar")]
    public async Task<IActionResult> GetWorkOrdersAsync(
        [FromQuery] DateTime fromUtc,
        [FromQuery] DateTime toUtc)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetWorkOrdersAsync(
                fromUtc,
                toUtc,
                userClaimsInfo.UserName);

            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(
                500,
                _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("technicians")]
    [Authorize(Roles = "Administrator,Auxiliar,Technician")]
    public async Task<IActionResult> GetTechniciansAsync(
        [FromQuery] DateTime fromUtc,
        [FromQuery] DateTime toUtc,
        [FromQuery] Guid? technicianId)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetTechniciansAsync(
                fromUtc,
                toUtc,
                technicianId,
                userClaimsInfo.UserName);

            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(
                500,
                _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("technician-tasks/{id:guid}")]
    [Authorize(Roles = "Administrator,Auxiliar,Technician")]
    public async Task<IActionResult> GetTechnicianTaskAsync(Guid id)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetTechnicianTaskAsync(
                id,
                userClaimsInfo.UserName);

            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(
                500,
                _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("client-workorders")]
    [Authorize(Roles = "Client")]
    public async Task<IActionResult> GetClientWorkOrdersAsync(
        [FromQuery] DateTime fromUtc,
        [FromQuery] DateTime toUtc)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetClientWorkOrdersAsync(
                fromUtc,
                toUtc,
                userClaimsInfo.UserName);

            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(
                500,
                _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }
}
