using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacesSecure;

namespace Tamx.AppBack.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/usernames")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin, Administrator, Auxiliar")]
[ApiController]
public class UserNamesController : ControllerBase
{
    private readonly IUserNameServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public UserNamesController(
        IUserNameServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet("check")]
    public async Task<IActionResult> CheckAsync([FromQuery] string? userName)
    {
        try
        {
            var response = await _unitOfWork.IsFreeAsync(userName);
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("suggest")]
    public async Task<IActionResult> SuggestAsync([FromQuery] string? firstName, [FromQuery] string? lastName)
    {
        try
        {
            var response = await _unitOfWork.SuggestAsync(firstName, lastName);
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }
}
