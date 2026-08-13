using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppBack.Controllers.v1.EntitiesGen;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/documenttypes")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class DocumentTypesController : ControllerBase
{
    private readonly IDocumentTypeServiceX _service;
    private readonly IStringLocalizer _localizer;

    public DocumentTypesController(IDocumentTypeServiceX service, IStringLocalizer localizer)
    {
        _service = service;
        _localizer = localizer;
    }

    [HttpGet("loadCombo")]
    public async Task<IActionResult> ComboAsync()
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.ComboAsync(claims.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(pagination, claims.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.GetAsync(id, claims.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> PostAsync(DocumentType model)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.AddAsync(model, claims.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpPut]
    public async Task<IActionResult> PutAsync(DocumentType model)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.UpdateAsync(model, claims.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _service.DeleteAsync(id, claims.UserName));
        }
        catch (ApplicationException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }
}
