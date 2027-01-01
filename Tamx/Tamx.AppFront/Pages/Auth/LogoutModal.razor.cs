using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.AuthenticationProviders;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.AppResponses;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Auth;

public partial class LogoutModal
{
    [Inject] private ILocalStorageService _localStorage { get; set; } = null!;
    [Inject] private ISessionServiceModel<SessionModelDTO> _sessionModel { get; set; } = null!;
    [Inject] private ILoginService LoginService { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    private bool IsLoggingOut;

    private async Task ConfirmLogout()
    {
        if (IsLoggingOut)
            return;

        IsLoggingOut = true;
        try
        {
            await _sessionModel.ClearSessionAsync("SessionDTO");
            await _localStorage.RemoveItemAsync("lastActivity");
            await LoginService.LogoutAsync();

            Navigation.NavigateTo("/login", forceLoad: true);
            _modalService.Close();
        }
        finally
        {
            IsLoggingOut = false;
        }
    }

    private void CloseModal()
    {
        _modalService.Close();
    }
}
