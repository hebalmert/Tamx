using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitesSoftSec;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftSecPage;

public partial class EditUsuario
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private Usuario? Usuario;
    private string BaseUrl = "/api/v1/usuarios";
    private bool isLoading = false;
    private bool IsSaving = false;
    private bool IsSendingEmail = false;
    protected override async Task OnInitializedAsync()
    {
        isLoading = true;
        var responseHttp = await _repository.GetAsync<Usuario>($"{BaseUrl}/{Id}");
        if (await _responseHandler.HandleErrorAsync(responseHttp)) return;
        Usuario = responseHttp.Response;
        isLoading = false;
    }

    private async Task Edit()
    {
        if (IsSaving)
            return;

        IsSaving = true;
        try
        {
            var responseHttp = await _repository.PutAsync($"{BaseUrl}", Usuario);
            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await _modalService.CloseAsync(ModalResult.Cancel());
    }

    private async Task ResendActivationEmailAsync()
    {
        if (Usuario is null || IsSendingEmail)
            return;

        IsSendingEmail = true;
        try
        {
            var responseHttp = await _repository.PostAsync($"{BaseUrl}/{Usuario.UsuarioId}/re-email", new { });
            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            await _sweetAlert.FireAsync(Localizer[nameof(Resource.ButtonResendEmail)], Localizer[nameof(Resource.ResendEmail_Success)], SweetAlertIcon.Success);
        }
        finally
        {
            IsSendingEmail = false;
        }
    }
}
