using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.Helper;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Auth;

public partial class ConfirmEmail
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigation { get; set; } = null!;
    [Inject] private HttpResponseHandler _httpHandler { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;

    [Parameter, SupplyParameterFromQuery] public string userid { get; set; } = string.Empty;
    [Parameter, SupplyParameterFromQuery] public string token { get; set; } = string.Empty;
    private bool IsConfirming;

    private async Task ConfirmAccountAsync()
    {
        if (IsConfirming)
            return;

        IsConfirming = true;
        try
        {
            var responseHttp = await _repository.GetAsync($"/api/v1/accounts/ConfirmEmail/?userId={userid}&token={token}");
            if (await _httpHandler.HandleErrorAsync(responseHttp))
            {
                _navigation.NavigateTo("/login");
                return;
            }

            await _sweetAlert.FireAsync(Localizer[nameof(Resource.EmailConfirmed)], Localizer[nameof(Resource.EmailConfirmedMsg)], SweetAlertIcon.Success);
            _navigation.NavigateTo("/login");
        }
        finally
        {
            IsConfirming = false;
        }
    }
}
