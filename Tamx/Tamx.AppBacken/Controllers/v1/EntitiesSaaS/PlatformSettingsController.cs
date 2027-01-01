using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceSaaS;
using Tamx.Domain.Entities;

namespace Tamx.AppBack.Controllers.EntitiesSaaS;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/platform-settings")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
[ApiController]
public class PlatformSettingsController : ControllerBase
{
    private readonly IPlatformSettingServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public PlatformSettingsController(
        IPlatformSettingServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync()
    {
        try
        {
            var response = await _unitOfWork.GetAsync();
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

    [HttpPut]
    public async Task<IActionResult> PutAsync([FromBody] PlatformSetting model)
    {
        try
        {
            var response = await _unitOfWork.SaveAsync(model);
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
