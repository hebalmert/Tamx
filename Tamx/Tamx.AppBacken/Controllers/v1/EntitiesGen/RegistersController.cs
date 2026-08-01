using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.DomainLogic.AppResponses;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.EntitiesGen;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/registers")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class RegistersController : ControllerBase
{
    private readonly IRegisterServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public RegistersController(
        IRegisterServiceX unitOfWork,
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
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);

            var response = await _unitOfWork.GetAsync(userClaimsInfo.UserName);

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
                _localizer[nameof(Resource.Generic_UnexpectedError)]
                + ": "
                + exception.Message);
        }
    }
}
