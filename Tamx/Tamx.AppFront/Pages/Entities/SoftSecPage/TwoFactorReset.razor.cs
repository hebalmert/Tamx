using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.AppResponses;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftSecPage;

//El administrador le apaga la verificacion en dos pasos a alguien de su empresa.
//
//Es la salida para quien perdio el telefono y gasto o perdio sus codigos de respaldo.
//No pide codigo, por eso solo lo puede hacer un administrador y sobre su propia gente:
//quien manda la peticion sale del token, no de la pantalla.
public partial class TwoFactorReset
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    private const string BaseUrl = "api/v1/two-factor/disable";

    [Parameter, EditorRequired] public string UserName { get; set; } = null!;
    [Parameter, EditorRequired] public string FullName { get; set; } = null!;

    private bool IsSaving { get; set; }

    private async Task ApagarAsync()
    {
        if (IsSaving)
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync<bool, bool>($"{BaseUrl}/{UserName}", true);

            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            //El modal se cierra primero y el aviso queda sobre la pantalla limpia
            await _modalService.CloseAsync(ModalResult.Ok());

            await _sweetAlert.FireAsync(
                Localizer[nameof(Resource.TwoFa_ResetTitle)],
                Localizer[nameof(Resource.TwoFa_ResetDone)],
                SweetAlertIcon.Success);
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task ReturnAction()
    {
        await _modalService.CloseAsync(ModalResult.Cancel());
    }
}
