using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.AppResponses;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Auth;

public partial class RecoverPassword
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigation { get; set; } = null!;
    [Inject] private HttpResponseHandler _httpHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;

    private RecoveryPassDTO RecoveryPassDTO = new();
    private bool IsSaving;

    private async Task SendRecoverPasswordEmailTokenAsync()
    {
        if (IsSaving)
            return;

        IsSaving = true;
        try
        {
            var responseHttp = await _repository.PostAsync("/api/v1/accounts/RecoverPassword", RecoveryPassDTO);
            if (await _httpHandler.HandleErrorAsync(responseHttp))
                return;

            _modalService.Close();
            _navigation.NavigateTo("/login");
            await _sweetAlert.FireAsync(Localizer[nameof(Resource.EmailSentTitle)], Localizer[nameof(Resource.EmailSentMsg)], SweetAlertIcon.Success);
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void CloseModal()
    {
        _modalService.Close();
    }
}
