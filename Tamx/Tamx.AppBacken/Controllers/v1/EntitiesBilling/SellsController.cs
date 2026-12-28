using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceBilling;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesBilling;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/sells")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Administrator,Auxiliar,Cachier,Collector")]
[ApiController]
public class SellsController : ControllerBase
{
    private readonly IBillingServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public SellsController(
        IBillingServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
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

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> GetPdfAsync(Guid id, [FromQuery] int offset)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetPdfAsync(id, offset, claims.UserName);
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
