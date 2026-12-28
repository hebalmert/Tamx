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

namespace Tamx.AppFront.Pages.EntitiesPayment.CxPBillPage;

public partial class CreateCxPBillPayment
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
    public Guid CxPBillId { get; set; }

    [Parameter]
    public decimal CurrentBalance { get; set; }

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public string? DocumentNumber { get; set; }

    [Parameter]
    public string? TechnicianName { get; set; }

    private CxPBillPaymentDTO Model = new();
    private List<IntItemModel> PaymentMethods = [];
    private bool IsSaving;

    //Las mismas reglas del servidor, explicadas antes de enviar
    private string? Problem
    {
        get
        {
            if (!Enum.IsDefined(Model.PaymentMethod)) return Localizer[nameof(Resource.Pay_NeedMethod)];
            if (Model.PaymentAmount <= 0) return Localizer[nameof(Resource.Pay_NeedAmount)];
            if (Model.PaymentAmount > CurrentBalance) return Localizer[nameof(Resource.Pay_OverBalance)];
            return null;
        }
    }

    private decimal RemainingBalance => decimal.Max(
        0,
        CurrentBalance - Model.PaymentAmount);

    protected override void OnInitialized()
    {
        Model.CxPBillId = CxPBillId;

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
                "/api/v1/cxpbills/payments",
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
        Model.PaymentAmount = CurrentBalance;
    }

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
