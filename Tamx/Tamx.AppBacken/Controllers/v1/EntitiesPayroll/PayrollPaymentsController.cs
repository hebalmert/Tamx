using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacePayroll;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesPayroll;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/payrollpayments")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator")]
[ApiController]
public class PayrollPaymentsController : ControllerBase
{
    private readonly IPayrollPaymentServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public PayrollPaymentsController(IPayrollPaymentServiceX unitOfWork, IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] PaginationDTO pagination, [FromQuery] Guid? employeeId, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.GetAsync(pagination, employeeId, offset, userClaimsInfo.UserName);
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

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummaryAsync([FromQuery] PaginationDTO pagination, [FromQuery] Guid? employeeId, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.GetSummaryAsync(pagination, employeeId, offset, userClaimsInfo.UserName);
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

    [HttpGet("employees")]
    public async Task<IActionResult> SearchEmployeesAsync([FromQuery] string? filter)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            var response = await _unitOfWork.SearchEmployeesAsync(filter, userClaimsInfo.UserName);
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
}
