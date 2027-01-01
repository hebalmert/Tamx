using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Pages.EntitiesPayment.CxPBillPage;
using Tamx.Domain.EntitiesPayment;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayment.TechnicianPaymentPage;

public partial class IndexTechnicianPayment
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/technicianpayments";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;
    private List<CxPBill>? Bills;
    private TechnicianPaymentSummaryDTO? Summary;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadSummaryAsync();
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

    private async Task LoadSummaryAsync()
    {
        var response = await Repository.GetAsync<TechnicianPaymentSummaryDTO>(
            $"{BaseUrl}/summary");

        if (!await Responses.HandleErrorAsync(response))
        {
            Summary = response.Response;
        }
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
        TotalRecords = response.HttpResponseMessage.Headers.TryGetValues("Counting", out var values)
            && int.TryParse(values.FirstOrDefault(), out int number)
                ? number
                : 0;
        await InvokeAsync(StateHasChanged);
    }

    private Task ShowHistoryAsync(CxPBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxPBillId", bill.CxPBillId },
            { "ApiBaseUrl", "/api/v1/technicianpayments" },
            { "CanPrint", true },
            { "Title", Localizer[nameof(Resource.PaymentHistory)].Value }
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

    private static int GetPaidPercent(CxPBill bill)
    {
        if (bill.Total <= 0) return 0;

        return (int)Math.Clamp(GetPaidAmount(bill) * 100 / bill.Total, 0, 100);
    }

    private static string GetStatusCss(CxPBill bill)
    {
        if (bill.Paid)
        {
            return "is-on";
        }

        return bill.Balance < bill.Total
            ? "is-pending"
            : "is-off";
    }
}
