using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Tamx.AppBack.Helper;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppServiceX.InterfacesSecure;
using Tamx.DomainLogic.AppResponses;

namespace Tamx.AppBack.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/accounts")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private const string RefreshCookie = "tamx.refreshToken";

        private readonly IAccountServiceX _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly IStringLocalizer _localizer;

        public AccountsController(IAccountServiceX accountUnitOfWork,
            IConfiguration configuration, IStringLocalizer localizer)
        {
            _unitOfWork = accountUnitOfWork;
            _configuration = configuration;
            _localizer = localizer;
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO modelo)
        {
            try
            {
                var response = await _unitOfWork.LoginAsync(modelo);
                // Si falta el codigo del segundo paso todavia no entro: sin cookie de refresco,
                // porque con ella pediria un token sin haber pasado la verificacion.
                if (response.WasSuccess && response.Result?.RequiresTwoFactor != true)
                {
                    var refresh = await _unitOfWork.CreateRefreshTokenAsync(modelo.UserName);
                    if (!refresh.WasSuccess)
                    {
                        return ResponseHelper.Format(refresh);
                    }

                    Response.Cookies.Append(RefreshCookie, refresh.Result!, BuildRefreshCookieOptions());
                }

                return ResponseHelper.Format(response);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }

        // El access token vive solo en memoria del front: al recargar se recupera con esta cookie
        [HttpPost("RefreshToken")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshTokenAsync()
        {
            try
            {
                var response = await _unitOfWork.RefreshTokenAsync(Request.Cookies[RefreshCookie] ?? string.Empty);
                if (!response.WasSuccess || response.Result is null)
                {
                    return ResponseHelper.Format(response);
                }

                // Rotacion: la cookie queda con el token nuevo
                Response.Cookies.Append(RefreshCookie, response.Result.RefreshToken, BuildRefreshCookieOptions());

                return Ok(response.Result.AccessToken);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }

        [HttpPost("Logout")]
        [AllowAnonymous]
        public async Task<IActionResult> LogoutAsync()
        {
            //La cookie se borra primero: aunque falle la base, el navegador ya no tiene sesion
            string refreshToken = Request.Cookies[RefreshCookie] ?? string.Empty;
            Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = "/api/v1/accounts" });

            try
            {
                await _unitOfWork.RevokeRefreshTokenAsync(refreshToken);

                return NoContent();
            }
            catch (Exception)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }

        private CookieOptions BuildRefreshCookieOptions()
        {
            IWebHostEnvironment environment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();

            return new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = !environment.IsDevelopment(),
                Path = "/api/v1/accounts"
            };
        }

        [HttpPost("RecoverPassword")]
        public async Task<IActionResult> RecoverPasswordAsync([FromBody] RecoveryPassDTO modelo)
        {
            try
            {
                var response = await _unitOfWork.RecoverPasswordAsync(modelo, _configuration["UrlFrontend"]!);
                return ResponseHelper.Format(response);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordDTO modelo)
        {
            try
            {
                var response = await _unitOfWork.ResetPasswordAsync(modelo);
                return ResponseHelper.Format(response);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }

        [HttpPost("changePassword")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> ChangePasswordAsync(ChangePasswordDTO modelo)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(_localizer["Generic_InvalidModel"]);
            }
            ClaimsDTOs userClaimsInfo = User.GetSecurityContextOrThrow(_localizer, HttpContext);

            try
            {
                var response = await _unitOfWork.ChangePasswordAsync(modelo, userClaimsInfo.UserName);
                return ResponseHelper.Format(response);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }

        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmailAsync(string userId, string token)
        {
            try
            {
                token = token.Replace(" ", "+");
                var response = await _unitOfWork.ConfirmEmailAsync(userId, token);
                return ResponseHelper.Format(response);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, _localizer["Generic_UnexpectedError"].Value);
            }
        }
    }
}
