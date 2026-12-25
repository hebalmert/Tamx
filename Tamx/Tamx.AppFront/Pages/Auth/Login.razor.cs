using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.AuthenticationProviders;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Tamx.AppFront.Pages.Auth;

public partial class Login
{
    [Inject] private ISessionServiceModel<SessionModelDTO> _sessionModel { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigation { get; set; } = null!;
    [Inject] private ILoginService _loginService { get; set; } = null!;
    [Inject] private HttpResponseHandler _httpHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    private LoginDTO loginDTO = new();
    private SessionModelDTO sessionModelDTO = new();
    private bool rememberMe;
    private bool isProcessing = false;
    private bool showPassword = false;

    //La clave ya fue correcta y el servidor pidio el segundo paso
    private bool requiereCodigo = false;

    private async Task LoginAsync()
    {
        isProcessing = true;

        var responseHttp = await _repository.PostAsync<LoginDTO, TokenDTO>("/api/v1/accounts/Login", loginDTO);
        if (await _httpHandler.HandleErrorAsync(responseHttp))
        {
            isProcessing = false;
            return;
        }

        //Verificacion en dos pasos: no viene token todavia, viene la peticion del codigo
        if (responseHttp.Response!.RequiresTwoFactor)
        {
            requiereCodigo = true;
            loginDTO.Code = string.Empty;
            isProcessing = false;
            return;
        }

        var token = responseHttp.Response.Token;
        await _loginService.LoginAsync(token);

        // Extraer claims directamente del token
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        var roles = jwt.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => c.Value)
            .ToList();
        var role = roles.FirstOrDefault() ?? string.Empty;
        sessionModelDTO.PhotoBase64 = responseHttp.Response.PhotoBase64;
        sessionModelDTO.LogoBase64 = responseHttp.Response.LogoBase64;
        sessionModelDTO.Role = role;
        sessionModelDTO.Expiration = responseHttp.Response.Expiration;
        await _sessionModel.SetSessionAsync(sessionModelDTO, "SessionDTO");

        isProcessing = false;
        var dashboardUrl = GetDashboardUrl(roles);

        _navigation.NavigateTo(dashboardUrl);
    }

    private static string GetDashboardUrl(IEnumerable<string> roles)
    {
        if (roles.Any(x => string.Equals(x, "Admin", StringComparison.OrdinalIgnoreCase)))
        {
            return "/saas-dashboard";
        }

        if (roles.Any(x => string.Equals(x, UserType.Client.ToString(), StringComparison.OrdinalIgnoreCase)))
        {
            return "/client-dashboard";
        }

        if (roles.Any(x => string.Equals(x, UserType.Technician.ToString(), StringComparison.OrdinalIgnoreCase)))
        {
            return "/tech-dashboard";
        }

        return "/dashboard";
    }

    private async Task OpenRecoverPasswordModal()
    {
        await _modalService.ShowAsync<RecoverPassword>();
    }

    //Se equivoco de cuenta: vuelve a usuario y clave
    private void VolverAlUsuario()
    {
        requiereCodigo = false;
        loginDTO.Code = string.Empty;
        loginDTO.Password = string.Empty;
    }

    private void TogglePasswordVisibility()
    {
        showPassword = !showPassword;
    }
}
