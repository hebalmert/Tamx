using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPortalPage;

public partial class ClientBills
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private const string BaseUrl = "api/v1/clientportal/bills";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;
    private List<PortalBillDTO>? Bills;
    private ClientPortalSummaryDTO? Summary;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadSummaryAsync();
            await LoadAsync();
        }
    }

    private async Task LoadSummaryAsync()
    {
        var response = await Repository.GetAsync<ClientPortalSummaryDTO>("api/v1/clientportal/summary");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Summary = response.Response;
    }

    private Task SelectedPage(int page)
    {
        return LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter)
                ? string.Empty
                : $"&filter={Uri.EscapeDataString(Filter)}");
        var response = await Repository.GetAsync<List<PortalBillDTO>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Bills = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        TotalRecords = response.HttpResponseMessage.Headers.TryGetValues("Counting", out var counting)
            ? int.Parse(counting.First())
            : Bills?.Count ?? 0;
        await InvokeAsync(StateHasChanged);
    }

    private Task ShowHistoryAsync(PortalBillDTO bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", bill.CxCBillId },
            { "ApiBaseUrl", "/api/v1/clientportal/bills" },
            { "Title", Localizer[nameof(Resource.PaymentHistory)].Value }
        };

        return Modal.ShowAsync(typeof(CxCBillPaymentHistory), parameters);
    }

    private async Task PrintAsync(Guid billId)
    {
        int offset = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

        var response = await Repository.GetFileAsync($"{BaseUrl}/{billId}/ticket?offset={offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "recibo.pdf");
    }

    private static decimal GetPaidAmount(PortalBillDTO bill)
    {
        return bill.CxCBillDetails.Sum(item => item.PaymentAmount);
    }

    private static int Percent(PortalBillDTO bill)
    {
        return bill.Total <= 0
            ? 0
            : (int)Math.Clamp((bill.Total - bill.Balance) * 100 / bill.Total, 0, 100);
    }

    private string GetStatusText(PortalBillDTO bill)
    {
        if (bill.Cancelled)
        {
            return Localizer[nameof(Resource.Cancelled)];
        }

        if (bill.Paid)
        {
            return Localizer[nameof(Resource.Paid)];
        }

        return bill.Balance < bill.Total
            ? Localizer[nameof(Resource.PartialPayment)]
            : Localizer[nameof(Resource.Pending)];
    }

    private static string GetStatusCss(PortalBillDTO bill)
    {
        if (bill.Cancelled)
        {
            return "is-off";
        }

        return bill.Paid ? "is-on" : "is-pending";
    }
}
