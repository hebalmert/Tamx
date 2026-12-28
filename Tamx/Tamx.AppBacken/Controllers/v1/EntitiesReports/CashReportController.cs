using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceReports;
using Tamx.DomainLogic.AppResponses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesReports;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/reports/cash")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator")]
[ApiController]
public class CashReportController : ControllerBase
{
    private readonly ICashReportServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public CashReportController(ICashReportServiceX unitOfWork, IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync([FromQuery] string? dateStart, [FromQuery] string? dateEnd, [FromQuery] int method, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.GetAsync(dateStart, dateEnd, method, offset, userClaimsInfo.UserName);
            return ResponseHelper.Format(response);
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("pdf")]
    public async Task<IActionResult> PdfAsync([FromQuery] string? dateStart, [FromQuery] string? dateEnd, [FromQuery] int method, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.PdfAsync(dateStart, dateEnd, method, offset, userClaimsInfo.UserName);
            if (!response.WasSuccess) return ResponseHelper.Format(response);
            return File(response.Result!, "application/pdf");
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("excel")]
    public async Task<IActionResult> ExcelAsync([FromQuery] string? dateStart, [FromQuery] string? dateEnd, [FromQuery] int method, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.ExcelAsync(dateStart, dateEnd, method, offset, userClaimsInfo.UserName);
            if (!response.WasSuccess) return ResponseHelper.Format(response);
            return File(response.Result!, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
        }
    }

    [HttpGet("methods")]
    public IActionResult Methods()
    {
        return Ok(_unitOfWork.Methods());
    }
}
