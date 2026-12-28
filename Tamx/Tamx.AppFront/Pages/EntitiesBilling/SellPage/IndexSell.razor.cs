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

public partial class IndexSell
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/sells";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;
    private List<SellListDTO>? Sells;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await LoadAsync();
    }

    private Task SelectedPage(int page) => LoadAsync(page);

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter) ? string.Empty : $"&filter={Uri.EscapeDataString(Filter)}");

        var response = await Repository.GetAsync<List<SellListDTO>>(url);
        if (await Responses.HandleErrorAsync(response)) return;

        Sells = response.Response;
        var headers = response.HttpResponseMessage.Headers;
        TotalPages = int.Parse(headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = headers.TryGetValues("Counting", out var counting) ? (int)double.Parse(counting.First()) : Sells?.Count ?? 0;
        await InvokeAsync(StateHasChanged);
    }

    private string StatusText(SellListDTO sell)
    {
        if (sell.Cancelled) return Localizer["Cancelled"];
        return sell.Paid ? Localizer["Paid"] : Localizer["PendingPayment"];
    }

    private static string StatusCss(SellListDTO sell)
    {
        if (sell.Cancelled) return "is-off";
        return sell.Paid ? "is-on" : "is-pending";
    }

    private void NavigateToDetails(Guid id) => Navigation.NavigateTo($"/sells/details/{id}");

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

            await LoadAsync(CurrentPage);
            await Alerts.FireAsync(
                Localizer[nameof(Resource.msg_CreateSuccessTitle)],
                Localizer[nameof(Resource.msg_CreateSuccessMessage)],
                SweetAlertIcon.Success);
        });
    }
}
