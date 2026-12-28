using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesBilling.SellPage;

public partial class DetailsSell
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }

    private SellViewDTO? Sell;

    private string StatusText => Sell!.Cancelled
        ? Localizer["Cancelled"]
        : Sell.Paid ? Localizer["Paid"] : Localizer["PendingPayment"];

    private string VehicleSummary => string.Join(" · ", new[] { Sell?.Year?.ToString(), Sell?.Color }
        .Where(part => !string.IsNullOrWhiteSpace(part)));

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<SellViewDTO>($"api/v1/sells/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/sells");
            return;
        }

        Sell = response.Response;
        await InvokeAsync(StateHasChanged);
    }

    private void Return() => Navigation.NavigateTo("/sells");

    //La factura se genera al momento; no queda archivo guardado
    private async Task PrintAsync(Guid sellId)
    {
        int offset = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

        var response = await Repository.GetFileAsync($"api/v1/sells/{sellId}/pdf?offset={offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "factura.pdf");
    }

    private Task ShowPaymentAsync(SellListDTO sell)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", sell.CxCBillId!.Value },
            { "CurrentBalance", sell.Balance },
            { "Title", Localizer["RegisterPayment"].Value },
            { "DocumentNumber", sell.InvoiceNumber ?? string.Empty },
            { "ClientName", sell.ClientName }
        };

        return Modal.ShowAsync(typeof(CreateCxCBillPayment), parameters, async result =>
        {
            if (!result.Succeeded) return;

            await LoadAsync();
            await Alerts.FireAsync(
                Localizer[nameof(Resource.msg_CreateSuccessTitle)],
                Localizer[nameof(Resource.msg_CreateSuccessMessage)],
                SweetAlertIcon.Success);
        });
    }
}
