using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayment.CxCBillPage;

public partial class CreateCxCBillPayment
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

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
    public decimal CurrentBalance { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private CxCBillPaymentDTO Model = new();
    private List<IntItemModel> PaymentMethods = [];
    private bool IsSaving;

    private decimal RemainingBalance => decimal.Max(
        0,
        CurrentBalance - Model.PaymentAmount - Model.DiscountAmount);

    protected override void OnInitialized()
    {
        Model.CxCBillId = CxCBillId;
        PaymentMethods = EnumMultilLanguage
            .GetEnumSelectList<PaymentMethod>()
            .ToList();
    }

    private async Task SaveAsync()
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync(
                "/api/v1/cxcbills/payments",
                Model);

            if (!await Responses.HandleErrorAsync(response))
            {
                await Modal.CloseAsync(ModalResult.Ok());
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void PaymentMethodChanged(ChangeEventArgs eventArgs)
    {
        if (int.TryParse(eventArgs.Value?.ToString(), out int value)
            && Enum.IsDefined(typeof(PaymentMethod), value))
        {
            Model.PaymentMethod = (PaymentMethod)value;
        }
    }

    private void PayInFull()
    {
        Model.DiscountAmount = 0;
        Model.PaymentAmount = CurrentBalance;
    }

    private void PayWithDiscount(decimal percentage)
    {
        Model.DiscountAmount = decimal.Round(
            CurrentBalance * percentage / 100,
            2);
        Model.PaymentAmount = CurrentBalance - Model.DiscountAmount;
    }

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
