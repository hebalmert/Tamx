using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacePayment;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesPayment;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/cxpbills")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Administrator,Auxiliar,Cachier")]
[ApiController]
public class CxPBillsController : ControllerBase
{
    private readonly ICxPBillServiceX _unitOfWork;
    private readonly ICxPTicketServiceX _tickets;
    private readonly IStringLocalizer _localizer;

    public CxPBillsController(
        ICxPBillServiceX unitOfWork,
        ICxPTicketServiceX tickets,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _tickets = tickets;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetAsync(
                pagination,
                claims.UserName);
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

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummaryAsync([FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetSummaryAsync(offset, claims.UserName);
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

    [HttpGet("{id:guid}/ticket")]
    public async Task<IActionResult> GetTicketAsync(Guid id, [FromQuery] Guid? payment, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _tickets.GetAsync(id, payment, offset, claims.UserName);
            if (!response.WasSuccess) return ResponseHelper.Format(response);
            return File(response.Result!, "application/pdf");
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

    [HttpPost("{id:guid}/ticket/email")]
    public async Task<IActionResult> SendTicketAsync(Guid id, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _tickets.SendAsync(id, offset, claims.UserName);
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetAsync(id, claims.UserName);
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

    [HttpPost("payments")]
    public async Task<IActionResult> PayAsync(CxPBillPaymentDTO model)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.PayAsync(model, claims.UserName);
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
