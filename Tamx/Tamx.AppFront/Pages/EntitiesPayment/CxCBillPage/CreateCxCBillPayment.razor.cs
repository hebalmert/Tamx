using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.AppFront.Shared;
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

    [Parameter]
    public string? DocumentNumber { get; set; }

    [Parameter]
    public string? ClientName { get; set; }

    private CxCBillPaymentDTO Model = new();
    private List<IntItemModel> PaymentMethods = [];
    private bool IsSaving;

    //Las mismas reglas del servidor, explicadas antes de enviar
    private string? Problem
    {
        get
        {
            if (!Enum.IsDefined(Model.PaymentMethod)) return Localizer[nameof(Resource.Pay_NeedMethod)];
            if (Model.PaymentAmount < 0 || Model.DiscountAmount < 0 || Model.PaymentAmount + Model.DiscountAmount <= 0) return Localizer[nameof(Resource.Pay_NeedAmount)];
            if (Model.PaymentAmount + Model.DiscountAmount > CurrentBalance) return Localizer[nameof(Resource.Pay_OverBalance)];
            if (Model.DiscountAmount > 0 && string.IsNullOrWhiteSpace(Model.Comment)) return Localizer[nameof(Resource.Pay_NeedComment)];
            return null;
        }
    }

    private decimal RemainingBalance => decimal.Max(
        0,
        CurrentBalance - Model.PaymentAmount - Model.DiscountAmount);

    protected override void OnInitialized()
    {
        Model.CxCBillId = CxCBillId;

        //Ningun metodo marcado hasta que lo escojan
        Model.PaymentMethod = 0;
        PaymentMethods = EnumMultilLanguage
            .GetEnumSelectList<PaymentMethod>()
            .Where(item => Enum.IsDefined((PaymentMethod)item.Value))
            .ToList();
    }

    private async Task SaveAsync()
    {
        if (IsSaving || Problem != null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            Model.OffsetMinutes = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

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

    private bool IsSelected(int value) => (int)Model.PaymentMethod == value;

    private static string MethodIcon(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "fa fa-money-bill",
        PaymentMethod.Card => "fa fa-credit-card",
        PaymentMethod.Transfer => "fa fa-building-columns",
        PaymentMethod.Check => "fa fa-money-check",
        _ => "fa fa-ellipsis"
    };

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
