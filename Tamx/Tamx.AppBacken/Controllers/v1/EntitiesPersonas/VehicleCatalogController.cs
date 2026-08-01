using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Tamx.AppBack.LoadCountries;

namespace Tamx.AppBack.Controllers.v1.EntitiesPersonas;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/vehiclecatalog")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrator,Auxiliar")]
[ApiController]
public class VehicleCatalogController : ControllerBase
{
    private readonly IVehicleCatalogApiService _vehicleCatalogApiService;
    private readonly IStringLocalizer _localizer;

    public VehicleCatalogController(IVehicleCatalogApiService vehicleCatalogApiService, IStringLocalizer localizer)
    {
        _vehicleCatalogApiService = vehicleCatalogApiService;
        _localizer = localizer;
    }

    [HttpGet("years")]
    public async Task<IActionResult> GetYearsAsync()
    {
        return Ok(await _vehicleCatalogApiService.GetYearsAsync());
    }

    [HttpGet("makes")]
    public async Task<IActionResult> GetMakesAsync()
    {
        try
        {
            return Ok(await _vehicleCatalogApiService.GetMakesAsync());
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("models")]
    public async Task<IActionResult> GetModelsAsync([FromQuery] int year, [FromQuery] string? make)
    {
        if (string.IsNullOrWhiteSpace(make))
        {
            return BadRequest("Debe seleccionar una marca.");
        }

        try
        {
            return Ok(await _vehicleCatalogApiService.GetModelsAsync(year, make));
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("types/{makeId}")]
    public async Task<IActionResult> GetTypesAsync(string makeId)
    {
        try
        {
            return Ok(await _vehicleCatalogApiService.GetVehicleTypesAsync(makeId));
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }

    [HttpGet("decode-vin/{vin}")]
    public async Task<IActionResult> DecodeVinAsync(string vin)
    {
        try
        {
            return Ok(await _vehicleCatalogApiService.DecodeVinAsync(vin));
        }
        catch (Exception exception)
        {
            return StatusCode(500, _localizer["Generic_UnexpectedError"] + ": " + exception.Message);
        }
    }
}
