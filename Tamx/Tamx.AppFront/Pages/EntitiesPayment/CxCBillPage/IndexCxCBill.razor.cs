using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;

public partial class IndexCxCBill
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/cxcbills";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;
    private List<CxCBillListDTO>? Bills;
    private CxCSummaryDTO? Summary;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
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
        var response = await Repository.GetAsync<List<CxCBillListDTO>>(url);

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
            ? (int)double.Parse(counting.First())
            : Bills?.Count ?? 0;

        await LoadSummaryAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadSummaryAsync()
    {
        int offset = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

        var response = await Repository.GetAsync<CxCSummaryDTO>($"{BaseUrl}/summary?offset={offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        Summary = response.Response;
    }

    private async Task ShowPaymentAsync(CxCBillListDTO bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", bill.CxCBillId },
            { "CurrentBalance", bill.Balance },
            { "Title", Localizer["RegisterPayment"].Value },
            { "DocumentNumber", bill.CollectionNumber ?? string.Empty },
            { "ClientName", bill.ClientName }
        };

        await Modal.ShowAsync(typeof(CreateCxCBillPayment), parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.msg_CreateSuccessTitle)],
                    Localizer[nameof(Resource.msg_CreateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private Task ShowHistoryAsync(CxCBillListDTO bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", bill.CxCBillId },
            { "Title", Localizer["PaymentHistory"].Value }
        };

        return Modal.ShowAsync(typeof(CxCBillPaymentHistory), parameters);
    }

    private bool SendingMail;

    private static int Offset => (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

    private async Task PrintTicketAsync(Guid id)
    {
        var response = await Repository.GetFileAsync($"{BaseUrl}/{id}/ticket?offset={Offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "recibo.pdf");
    }

    private async Task EmailTicketAsync(Guid id)
    {
        if (SendingMail) return;
        SendingMail = true;

        try
        {
            var response = await Repository.PostAsync($"{BaseUrl}/{id}/ticket/email?offset={Offset}", new { });
            if (await Responses.HandleErrorAsync(response)) return;

            await Alerts.FireAsync(Localizer[nameof(Resource.Mail_Send)], Localizer[nameof(Resource.Mail_Sent)], SweetAlertIcon.Success);
        }
        finally
        {
            SendingMail = false;
        }
    }

    private static int Percent(CxCBillListDTO bill)
    {
        return bill.Total <= 0 ? 0 : (int)Math.Clamp(bill.PaidAmount * 100 / bill.Total, 0, 100);
    }

    private string StatusText(CxCBillListDTO bill)
    {
        if (bill.Cancelled) return Localizer["Cancelled"];
        if (bill.Paid) return Localizer["Paid"];

        return bill.Balance < bill.Total ? Localizer["PartialPayment"] : Localizer["Pending"];
    }

    private static string StatusCss(CxCBillListDTO bill)
    {
        if (bill.Cancelled) return "is-off";

        return bill.Paid ? "is-on" : "is-pending";
    }
}
