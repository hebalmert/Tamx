using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.AppResponses;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Auth;

//La verificacion en dos pasos de la propia cuenta.
//
//Tres momentos, uno a la vez: la cuenta ya protegida, el enrolamiento con el QR, y los
//codigos de respaldo recien generados. El usuario nunca viaja: sale del token.
public partial class TwoFactorSetup
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    private const string BaseUrl = "api/v1/two-factor";

    //Los codigos de respaldo tapan todo lo demas: se ven una sola vez y hay que leerlos
    private enum Momento { Normal, Codigos }

    private Momento Paso { get; set; } = Momento.Normal;
    private TwoFactorStatusDTO? Estado { get; set; }
    private TwoFactorSetupDTO? Setup { get; set; }
    private List<string> Codigos { get; set; } = new();
    private string Codigo { get; set; } = string.Empty;
    private bool IsLoading { get; set; } = true;
    private bool IsSaving { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        IsLoading = true;

        var responseHttp = await _repository.GetAsync<TwoFactorStatusDTO>(BaseUrl);

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            IsLoading = false;
            return;
        }

        Estado = responseHttp.Response;

        //Si todavia no la tiene activa, se trae el QR de una vez:
        //asi la pantalla abre lista para escanear y no hay un clic de mas.
        if (Estado is not null && !Estado.Enabled)
        {
            await CargarSetupAsync();
        }

        IsLoading = false;
    }

    private async Task CargarSetupAsync()
    {
        var responseHttp = await _repository.GetAsync<TwoFactorSetupDTO>($"{BaseUrl}/setup");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
            return;

        Setup = responseHttp.Response;
    }

    private async Task ActivarAsync()
    {
        if (IsSaving || !await TengoCodigoAsync())
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync<TwoFactorCodeDTO, List<string>>(
                $"{BaseUrl}/enable", new TwoFactorCodeDTO { Code = Codigo });

            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            Codigos = responseHttp.Response ?? new List<string>();
            Paso = Momento.Codigos;
            Codigo = string.Empty;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task DesactivarAsync()
    {
        if (IsSaving || !await TengoCodigoAsync())
            return;

        var confirmacion = await _sweetAlert.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.TwoFa_Disable)],
            Text = Localizer[nameof(Resource.TwoFa_Subtitle)],
            Icon = SweetAlertIcon.Warning,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.ButtonContinue)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (string.IsNullOrEmpty(confirmacion.Value))
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync<TwoFactorCodeDTO, bool>(
                $"{BaseUrl}/disable", new TwoFactorCodeDTO { Code = Codigo });

            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            await _sweetAlert.FireAsync(
                Localizer[nameof(Resource.TwoFa_Title)],
                Localizer[nameof(Resource.TwoFa_TurnedOff)],
                SweetAlertIcon.Success);

            await ReturnAction();
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task GenerarCodigosAsync()
    {
        if (IsSaving || !await TengoCodigoAsync())
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync<TwoFactorCodeDTO, List<string>>(
                $"{BaseUrl}/recovery-codes", new TwoFactorCodeDTO { Code = Codigo });

            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            Codigos = responseHttp.Response ?? new List<string>();
            Paso = Momento.Codigos;
            Codigo = string.Empty;
        }
        finally
        {
            IsSaving = false;
        }
    }

    //Se avisa aqui y no se manda al servidor un codigo vacio
    private async Task<bool> TengoCodigoAsync()
    {
        if (!string.IsNullOrWhiteSpace(Codigo))
            return true;

        await _sweetAlert.FireAsync(
            Localizer[nameof(Resource.TwoFa_Title)],
            Localizer[nameof(Resource.TwoFa_StepConfirm)],
            SweetAlertIcon.Warning);

        return false;
    }

    private async Task ReturnAction()
    {
        await _modalService.CloseAsync(ModalResult.Ok());
    }
}
