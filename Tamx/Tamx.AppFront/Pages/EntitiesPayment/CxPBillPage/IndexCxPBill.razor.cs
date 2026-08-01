using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayment;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayment.CxPBillPage;

public partial class IndexCxPBill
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

    private const string BaseUrl = "api/v1/cxpbills";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private List<CxPBill>? Bills;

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
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowPaymentAsync(CxPBill bill)
    {
        var parameters = new Dictionary<string, object>
        {
            { "CxPBillId", bill.CxPBillId },
            { "CurrentBalance", bill.Balance },
            { "Title", Localizer[nameof(Resource.RegisterPayment)].Value }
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

    private static string GetStatusCss(CxPBill bill)
    {
        if (bill.Paid)
        {
            return "badge bg-success";
        }

        return bill.Balance < bill.Total
            ? "badge bg-warning text-dark"
            : "badge bg-secondary";
    }
}
