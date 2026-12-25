using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.TechnicianPage;

public partial class FormTecPaymentConfig
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [Parameter, EditorRequired]
    public TecPaymentConfig PaymentConfig { get; set; } = null!;

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    private List<IntItemModel>? PaymentMethods;

    protected override void OnInitialized()
    {
        PaymentMethods = EnumMultilLanguage.GetEnumSelectList<TecPaymentMethod>();
    }

    private void PaymentMethodChanged(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out int value) &&
            Enum.IsDefined(typeof(TecPaymentMethod), value))
        {
            PaymentConfig.PaymentMethod = (TecPaymentMethod)value;
        }
    }

    private string PaymentValueLabel => PaymentConfig.PaymentMethod switch
    {
        TecPaymentMethod.PercentagePerWork => "%",
        TecPaymentMethod.FixedAmountPerWork => EnumMultilLanguage.GetLocalizedName(TecPaymentMethod.FixedAmountPerWork),
        _ => EnumMultilLanguage.GetLocalizedName(TecPaymentMethod.MonthlySalary)
    };
}
