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
[Route("api/v{version:apiVersion}/productstorages")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class ProductStoragesController : ControllerBase
{
    private readonly IProductStorageServiceX _service;
    private readonly IStringLocalizer _localizer;
    public ProductStoragesController(IProductStorageServiceX service, IStringLocalizer localizer) { _service = service; _localizer = localizer; }
    [HttpGet] public async Task<IActionResult> GetAsync([FromQuery] PaginationDTO pagination) { ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext); return ResponseHelper.Format(await _service.GetAsync(pagination, context.UserName)); }
    [HttpGet("{id:guid}")] public async Task<IActionResult> GetAsync(Guid id) { ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext); return ResponseHelper.Format(await _service.GetAsync(id, context.UserName)); }
    [HttpGet("loadCombo")] public async Task<IActionResult> ComboAsync() { ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext); return ResponseHelper.Format(await _service.ComboAsync(context.UserName)); }
    [HttpPost] public async Task<IActionResult> PostAsync(ProductStorage model) { ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext); return ResponseHelper.Format(await _service.AddAsync(model, context.UserName)); }
    [HttpPut] public async Task<IActionResult> PutAsync(ProductStorage model) { ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext); return ResponseHelper.Format(await _service.UpdateAsync(model, context.UserName)); }
    [HttpDelete("{id:guid}")] public async Task<IActionResult> DeleteAsync(Guid id) { ClaimsDTOs context = User.GetSecurityContextOrThrow(_localizer, HttpContext); return ResponseHelper.Format(await _service.DeleteAsync(id, context.UserName)); }
}
