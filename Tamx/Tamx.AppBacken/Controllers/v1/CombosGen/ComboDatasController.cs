using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntities;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.AppResponses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.CombosGen;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/combosData")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar,Cachier,Collector,Technician")]
[ApiController]
public class ComboDatasController : ControllerBase
{
    private readonly IStateServiceX _stateUnitOfWork;
    private readonly ICityServiceX _cityUnitOfWork;
    private readonly IStringLocalizer _localizer;

    public ComboDatasController(
        IStateServiceX stateUnitOfWork,
        ICityServiceX cityUnitOfWork,
        IStringLocalizer localizer)
    {
        _stateUnitOfWork = stateUnitOfWork;
        _cityUnitOfWork = cityUnitOfWork;
        _localizer = localizer;
    }

    [HttpGet("ComboState")]
    public async Task<IActionResult> GetComboStateAsync()
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _stateUnitOfWork.ComboAsync(userClaimsInfo);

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

    [HttpGet("ComboCity/{id:int}")]
    public async Task<IActionResult> GetComboCityAsync(int id)
    {
        try
        {
            var response = await _cityUnitOfWork.ComboAsync(id);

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
