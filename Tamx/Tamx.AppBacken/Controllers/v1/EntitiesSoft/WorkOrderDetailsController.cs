using Asp.Versioning;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Tamx.AppBack.Controllers.v1.EntitiesSoft;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/workorderdetails")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = "Administrator,Auxiliar")]
[ApiController]
public class WorkOrderDetailsController : ControllerBase
{
    private readonly IWorkOrderDetailServiceX _unitOfWork;
    private readonly IStringLocalizer _localizer;

    public WorkOrderDetailsController(
        IWorkOrderDetailServiceX unitOfWork,
        IStringLocalizer localizer)
    {
        _unitOfWork = unitOfWork;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync(
        [FromQuery] Guid workOrderId,
        [FromQuery] PaginationDTO pagination)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetAsync(
                workOrderId,
                pagination,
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetAsync(id, userClaimsInfo.UserName);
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

    [HttpGet("{workOrderId:guid}/bill")]
    public async Task<IActionResult> GetBillAsync(Guid workOrderId)
    {
        try
        {
            ClaimsDTOs claims = User.GetSecurityContextOrThrow(_localizer, HttpContext);
            return ResponseHelper.Format(await _unitOfWork.GetBillAsync(workOrderId, claims.UserName));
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

    [HttpGet("form-data")]
    public async Task<IActionResult> GetFormDataAsync([FromQuery] Guid? id = null)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetFormDataAsync(
                userClaimsInfo.UserName,
                id);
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
    public async Task<IActionResult> PostAsync(WorkOrderDetail model)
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

    [HttpGet("{id:guid}/status-options")]
    public async Task<IActionResult> GetStatusOptionsAsync(Guid id)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetStatusOptionsAsync(
                id,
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

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> GetHistoryAsync(Guid id)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.GetHistoryAsync(
                id,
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

    [HttpPut]
    public async Task<IActionResult> PutAsync(WorkOrderDetail model)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.UpdateAsync(model, userClaimsInfo.UserName);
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

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.DeleteAsync(id, userClaimsInfo.UserName);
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

    [HttpPut("status")]
    public async Task<IActionResult> ChangeStatusAsync(
        WorkOrderDetailStatusUpdateDTO model)
    {
        try
        {
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(
                _localizer,
                HttpContext);
            var response = await _unitOfWork.ChangeStatusAsync(
                model,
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
}
