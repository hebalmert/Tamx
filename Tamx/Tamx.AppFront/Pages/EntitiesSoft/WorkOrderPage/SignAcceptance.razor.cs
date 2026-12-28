using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class SignAcceptance
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    [Parameter] public Guid WorkOrderId { get; set; }

    private const string CanvasId = "tamx-acceptance-signature";
    private bool IsSaving;

    //El lienzo ya existe despues del primer dibujado
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await JS.InvokeVoidAsync("spixSignature.init", CanvasId);
    }

    private async Task ClearAsync() => await JS.InvokeVoidAsync("spixSignature.clear");

    private async Task SaveAsync()
    {
        if (IsSaving) return;

        string signature = await JS.InvokeAsync<string>("spixSignature.getBase64");

        if (string.IsNullOrWhiteSpace(signature))
        {
            await Alerts.FireAsync(string.Empty, Localizer[nameof(Resource.Acceptance_SignHint)], SweetAlertIcon.Warning);
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync("api/v1/workorders/acceptance/sign", new
            {
                WorkOrderId,
                SignatureBase64 = signature
            });

            if (await Responses.HandleErrorAsync(response)) return;

            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Return() => Modal.CloseAsync(ModalResult.Cancel());
}
