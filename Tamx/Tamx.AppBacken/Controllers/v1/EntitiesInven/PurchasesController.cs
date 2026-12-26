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
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.GetAsync(pagination, context.UserName));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.GetAsync(id, context.UserName));
    }

    [HttpPost]
    public async Task<IActionResult> PostAsync(Purchase model)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.AddAsync(model, context.UserName));
    }

    [HttpPost("details")]
    public async Task<IActionResult> AddDetailAsync(PurchaseDetail model)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.AddDetailAsync(model, context.UserName));
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> CompleteAsync(Guid id, [FromQuery] bool updatePrices)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.CompleteAsync(id, updatePrices, context.UserName));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelAsync(Guid id)
    {
        ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext);
        return ResponseHelper.Format(await _service.CancelAsync(id, context.UserName));
    }
}
