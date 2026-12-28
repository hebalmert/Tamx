using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayment;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesPayment.CxPBillPage;

public partial class IndexCxPBill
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

    private const string BaseUrl = "api/v1/cxpbills";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private List<CxPBill>? Bills;
    private CxPSummaryDTO? Summary;
    private int TotalRecords;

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
                : $"&filter={Filter}");
        var response = await Repository.GetAsync<List<CxPBill>>(url);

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
            && int.TryParse(counting.FirstOrDefault(), out int total)
            ? total
            : Bills?.Count ?? 0;

        await LoadSummaryAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowPaymentAsync(CxPBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxPBillId", bill.CxPBillId },
            { "CurrentBalance", bill.Balance },
            { "Title", Localizer[nameof(Resource.RegisterPayment)].Value },
            { "DocumentNumber", bill.PaymentOrderNumber ?? string.Empty },
            { "TechnicianName", bill.TechnicianName }
        };

        await Modal.ShowAsync(typeof(CreateCxPBillPayment), parameters, async result =>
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

    private Task ShowHistoryAsync(CxPBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxPBillId", bill.CxPBillId },
            { "Title", Localizer[nameof(Resource.PaymentHistory)].Value },
            { "CanPrint", true }
        };

        return Modal.ShowAsync(typeof(CxPBillPaymentHistory), parameters);
    }

    private static decimal GetPaidAmount(CxPBill bill)
    {
        return bill.CxPBillDetails?.Sum(item => item.PaymentAmount) ?? 0;
    }

    private string GetStatusText(CxPBill bill)
    {
        return bill.Paid
            ? Localizer[nameof(Resource.Paid)]
            : bill.Balance < bill.Total
                ? Localizer[nameof(Resource.PartialPayment)]
                : Localizer[nameof(Resource.Pending)];
    }

    private bool SendingMail;

    private static int Offset => (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

    private async Task PrintTicketAsync(Guid id)
    {
        var response = await Repository.GetFileAsync($"{BaseUrl}/{id}/ticket?offset={Offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "pago.pdf");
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

    private static int Percent(CxPBill bill)
    {
        return bill.Total <= 0 ? 0 : (int)Math.Min(100, GetPaidAmount(bill) * 100 / bill.Total);
    }

    private async Task LoadSummaryAsync()
    {
        int offset = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

        var response = await Repository.GetAsync<CxPSummaryDTO>($"{BaseUrl}/summary?offset={offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        Summary = response.Response;
    }
}
