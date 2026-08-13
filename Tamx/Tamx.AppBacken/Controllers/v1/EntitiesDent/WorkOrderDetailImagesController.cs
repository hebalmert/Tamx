using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.EnumTypes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesDent;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/workorderdetailimages")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Administrator,Auxiliar,Technician")]
[ApiController]
public class WorkOrderDetailImagesController : ControllerBase
{
    private readonly IWorkOrderDetailImageServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public WorkOrderDetailImagesController(
        IWorkOrderDetailImageServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet("{workOrderDetailId:guid}/{imageType:int}")]
    public async Task<IActionResult> GetAsync(Guid workOrderDetailId, WorkOrderImageType imageType)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetAsync(
                workOrderDetailId,
                imageType,
                userClaimsInfo.UserName);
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

    [HttpPost]
    public async Task<IActionResult> PostAsync(WorkOrderDetailImageDTO model)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.AddAsync(model, userClaimsInfo.UserName);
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

    [HttpDelete("{imageId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid imageId)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.DeleteAsync(imageId, userClaimsInfo.UserName);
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
