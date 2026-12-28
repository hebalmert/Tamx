using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesPersonas;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/vehiclehistory")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Administrator,Auxiliar")]
[ApiController]
public class VehicleHistoryController : ControllerBase
{
    private readonly IVehicleHistoryServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public VehicleHistoryController(
        IVehicleHistoryServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchAsync([FromQuery] string? filter)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.SearchAsync(filter, userClaimsInfo.UserName);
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

    [HttpGet("{vehicleId:guid}")]
    public async Task<IActionResult> GetAsync(Guid vehicleId, [FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetAsync(
                vehicleId,
                pagination,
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
