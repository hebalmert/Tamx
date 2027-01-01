using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesPersonas;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/clientportal")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Client")]
[ApiController]
public class ClientPortalController : ControllerBase
{
    private readonly IClientPortalServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public ClientPortalController(
        IClientPortalServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummaryAsync()
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetSummaryAsync(claims.UserName);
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

    [HttpGet("bills")]
    public async Task<IActionResult> GetBillsAsync([FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetBillsAsync(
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

    [HttpGet("bills/{id:guid}")]
    public async Task<IActionResult> GetBillAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetBillAsync(id, claims.UserName);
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
    public async Task<IActionResult> GetWorkOrdersAsync(
        [FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetWorkOrdersAsync(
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

    [HttpGet("workorders/{id:guid}")]
    public async Task<IActionResult> GetWorkOrderAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetWorkOrderAsync(id, claims.UserName);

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

    [HttpGet("detail-images/{workOrderDetailId:guid}/{imageType:int}")]
    public async Task<IActionResult> GetDetailImagesAsync(Guid workOrderDetailId, WorkOrderImageType imageType)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetDetailImagesAsync(
                workOrderDetailId,
                imageType,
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

    [HttpGet("bills/{id:guid}/ticket")]
    public async Task<IActionResult> GetTicketAsync(Guid id, [FromQuery] Guid? payment, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetTicketAsync(id, payment, offset, claims.UserName);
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
}
