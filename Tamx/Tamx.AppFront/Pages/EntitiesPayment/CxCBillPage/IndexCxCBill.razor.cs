using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayment;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;

public partial class IndexCxCBill
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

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

    private async Task ShowPaymentAsync(CxCBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", bill.CxCBillId },
            { "CurrentBalance", bill.Balance },
            { "Title", Localizer["RegisterPayment"].Value }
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

    private Task ShowHistoryAsync(CxCBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxCBillId", bill.CxCBillId },
            { "Title", Localizer["PaymentHistory"].Value }
        };

        return Modal.ShowAsync(typeof(CxCBillPaymentHistory), parameters);
    }

    private static decimal GetPaidAmount(CxCBill bill)
    {
        return bill.CxCBillDetails?.Sum(item => item.PaymentAmount) ?? 0;
    }

    private static decimal GetDiscountAmount(CxCBill bill)
    {
        return bill.CxCBillDetails?.Sum(item => item.DiscountAmount) ?? 0;
    }

    private string GetStatusText(CxCBill bill)
    {
        if (bill.Cancelled)
        {
            return Localizer["Cancelled"];
        }

        if (bill.Paid)
        {
            return Localizer["Paid"];
        }

        return bill.Balance < bill.Total
            ? Localizer["PartialPayment"]
            : Localizer["Pending"];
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
