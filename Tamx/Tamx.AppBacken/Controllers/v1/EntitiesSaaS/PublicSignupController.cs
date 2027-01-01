using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Microsoft.AspNetCore.RateLimiting;
using Tamx.AppServiceX.InterfaceSaaS;
using Tamx.AppServiceX.InterfacesSecure;
using Tamx.DomainLogic.EntitiesSaaSDTO;

namespace Tamx.AppBack.Controllers.EntitiesSaaS;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/public-signup")]
[AllowAnonymous]
[ApiController]
public class PublicSignupController : ControllerBase
{
    private readonly IPublicSignupServiceX _unitOfWork;
    private readonly IUserNameServiceX _userNames;
    private readonly IConfiguration _configuration;
    private readonly IStringLocalizer _localizer;

    public PublicSignupController(
        IPublicSignupServiceX unitOfWork,
        IUserNameServiceX userNames,
        IConfiguration configuration,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _userNames = userNames;
        _configuration = configuration;
        _localizer = localizer;
    }

    [HttpGet("landing")]
    public async Task<IActionResult> LandingAsync()
    {
        try
        {
            var response = await _unitOfWork.GetLandingAsync();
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

    [HttpGet("terms")]
    public async Task<IActionResult> TermsAsync()
    {
        try
        {
            var response = await _unitOfWork.GetTermsAsync();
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

    [HttpGet("countries")]
    public async Task<IActionResult> CountriesAsync()
    {
        try
        {
            var response = await _unitOfWork.CountriesComboAsync();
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

    [HttpGet("usernames/check")]
    [EnableRateLimiting("lookup")]
    public async Task<IActionResult> CheckUserNameAsync([FromQuery] string? userName)
    {
        try
        {
            var response = await _userNames.IsFreeAsync(userName);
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

    [HttpGet("usernames/suggest")]
    [EnableRateLimiting("lookup")]
    public async Task<IActionResult> SuggestUserNameAsync([FromQuery] string? firstName, [FromQuery] string? lastName)
    {
        try
        {
            var response = await _userNames.SuggestAsync(firstName, lastName);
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

    [HttpGet("email-check")]
    [EnableRateLimiting("lookup")]
    public async Task<IActionResult> CheckEmailAsync([FromQuery] string? email)
    {
        try
        {
            var response = await _unitOfWork.EmailIsFreeAsync(email);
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

    [HttpPost("register")]
    [EnableRateLimiting("signup")]
    public async Task<IActionResult> RegisterAsync([FromBody] SignupRequestDTO model)
    {
        try
        {
            string? sourceIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            string userAgent = Request.Headers.UserAgent.ToString();

            var response = await _unitOfWork.RegisterAsync(model, _configuration["UrlFrontend"]!, sourceIp, userAgent);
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
