using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Helper;

//Pide el comprobante de un traslado o descargue y lo abre
public class InventoryVoucher
{
    private readonly IRepository _repository;
    private readonly HttpResponseHandler _responses;
    private readonly IJSRuntime _js;
    private readonly SweetAlertService _alerts;
    private readonly IStringLocalizer<Resource> _localizer;

    public InventoryVoucher(
        IRepository repository,
        HttpResponseHandler responses,
        IJSRuntime js,
        SweetAlertService alerts,
        IStringLocalizer<Resource> localizer)
    {
        _repository = repository;
        _responses = responses;
        _js = js;
        _alerts = alerts;
        _localizer = localizer;
    }

    //Aviso despues de guardar, con la opcion de ver el comprobante
    public async Task OfferAsync(string title, Guid? movementId)
    {
        var answer = await _alerts.FireAsync(new SweetAlertOptions
        {
            Title = title,
            Text = _localizer[nameof(Resource.Inv_ViewVoucherAsk)].Value,
            Icon = SweetAlertIcon.Success,
            ShowCancelButton = true,
            ConfirmButtonText = _localizer[nameof(Resource.Inv_ViewVoucher)].Value,
            CancelButtonText = _localizer[nameof(Resource.Inv_NotNow)].Value
        });
        if (answer.IsDismissed || answer.Value != "true" || movementId is not { } id) return;

        await ShowAsync(id);
    }

    public async Task ShowAsync(Guid movementId)
    {
        //La fecha se guarda en UTC: se envia la diferencia horaria del navegador
        int offset = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

        var response = await _repository.GetFileAsync($"api/v1/inventory/voucher/{movementId}?offset={offset}");
        if (await _responses.HandleErrorAsync(response)) return;

        await _js.InvokeVoidAsync("abrirPdf", response.Response, "comprobante.pdf");
    }
}
