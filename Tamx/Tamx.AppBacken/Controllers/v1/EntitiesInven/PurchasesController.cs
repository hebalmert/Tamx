using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesInven;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/purchases")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class PurchasesController : ControllerBase
{
    private readonly IPurchaseServiceX _service;
    private readonly IStringLocalizer _localizer;

    public PurchasesController(IPurchaseServiceX service, IStringLocalizer localizer)
    {
        _service = service;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(pagination, context.UserName));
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(id, context.UserName));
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

    [HttpPost]
    public async Task<IActionResult> PostAsync(Purchase model)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.AddAsync(model, context.UserName));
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

    [HttpPost("details")]
    public async Task<IActionResult> AddDetailAsync(PurchaseDetail model)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.AddDetailAsync(model, context.UserName));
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

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> CompleteAsync(Guid id, [FromQuery] bool updatePrices)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.CompleteAsync(id, updatePrices, context.UserName));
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

    [HttpGet("storagesCombo")]
    public async Task<IActionResult> StoragesComboAsync()
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.StoragesComboAsync(context.UserName));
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

    [HttpPut]
    public async Task<IActionResult> PutAsync(Purchase model)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.UpdateAsync(model, context.UserName));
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

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.DeleteAsync(id, context.UserName));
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

    [HttpPut("details")]
    public async Task<IActionResult> UpdateDetailAsync(PurchaseDetail model)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.UpdateDetailAsync(model, context.UserName));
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

    [HttpDelete("details/{id:guid}")]
    public async Task<IActionResult> DeleteDetailAsync(Guid id)
    {
        try
        {
            ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.DeleteDetailAsync(id, context.UserName));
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
