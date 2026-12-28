using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;

public partial class CxCBillPaymentHistory
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [Parameter]
    public Guid CxCBillId { get; set; }

    [Parameter]
    public string ApiBaseUrl { get; set; } = "/api/v1/cxcbills";

    [Parameter]
    public string? Title { get; set; }

    private CxCBill? Bill;
    private List<CxCBillDetail>? Payments;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<CxCBill>(
            $"{ApiBaseUrl}/{CxCBillId}");

        if (!await Responses.HandleErrorAsync(response))
        {
            Bill = response.Response;
            Payments = Bill?.CxCBillDetails?
                .OrderByDescending(item => item.DateCreated)
                .ToList() ?? [];
        }
    }

    private async Task PrintTicketAsync(Guid paymentId)
    {
        int offset = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

        var response = await Repository.GetFileAsync($"{ApiBaseUrl}/{CxCBillId}/ticket?payment={paymentId}&offset={offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "recibo.pdf");
    }

    private string GetPaymentMethodName(PaymentMethod paymentMethod)
    {
        return EnumMultilLanguage.GetLocalizedName(paymentMethod);
    }

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
