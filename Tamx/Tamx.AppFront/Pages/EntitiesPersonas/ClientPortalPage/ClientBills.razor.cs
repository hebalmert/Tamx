using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;
using Tamx.Domain.EntitiesPayment;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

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

    private const string BaseUrl = "api/v1/clientportal/bills";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private List<CxCBill>? Bills;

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
        var response = await Repository.GetAsync<List<CxCBill>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Bills = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private Task ShowHistoryAsync(CxCBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", bill.CxCBillId },
            { "ApiBaseUrl", "/api/v1/clientportal/bills" },
            { "Title", Localizer[nameof(Resource.PaymentHistory)].Value }
        };

        return Modal.ShowAsync(typeof(CxCBillPaymentHistory), parameters);
    }

    private static decimal GetPaidAmount(CxCBill bill)
    {
        return bill.CxCBillDetails?.Sum(item => item.PaymentAmount) ?? 0;
    }

    private string GetStatusText(CxCBill bill)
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

    private static string GetStatusCss(CxCBill bill)
    {
        if (bill.Cancelled)
        {
            return "badge bg-danger";
        }

        if (bill.Paid)
        {
            return "badge bg-success";
        }

        return bill.Balance < bill.Total
            ? "badge bg-warning text-dark"
            : "badge bg-secondary";
    }
}
