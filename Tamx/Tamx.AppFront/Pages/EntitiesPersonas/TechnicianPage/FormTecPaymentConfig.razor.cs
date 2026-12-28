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

    [Parameter]
    public string? TechnicianName { get; set; }

    //Monto de muestra para el ejemplo
    private const decimal SampleService = 10000;

    private List<IntItemModel> PaymentMethods = [];

    //Un registro nuevo llega en cero: ninguna tarjeta queda marcada
    private bool HasMethod => Enum.IsDefined(PaymentConfig.PaymentMethod);

    protected override void OnInitialized()
    {
        PaymentMethods = EnumMultilLanguage.GetEnumSelectList<TecPaymentMethod>();
    }

    private bool IsSelected(int value) => (int)PaymentConfig.PaymentMethod == value;

    private void SelectMethod(TecPaymentMethod method)
    {
        if (PaymentConfig.PaymentMethod == method) return;

        //El valor no se arrastra: 10 por ciento no es lo mismo que 10 de valor fijo
        PaymentConfig.PaymentMethod = method;
        PaymentConfig.PaymentValue = 0;
    }

    private static string MethodIcon(TecPaymentMethod method) => method switch
    {
        TecPaymentMethod.PercentagePerWork => "fa fa-percent",
        TecPaymentMethod.FixedAmountPerWork => "fa fa-money-bill-wave",
        _ => "fa fa-calendar-check"
    };

    private string Summary => !HasMethod
        ? Localizer[nameof(Resource.Pay_NotConfigured)]
        : PaymentConfig.PaymentMethod == TecPaymentMethod.PercentagePerWork
            ? $"{PaymentConfig.PaymentValue:#,##0.##} %"
            : PaymentConfig.PaymentValue.ToString("N2");

    private string SummaryDetail => !HasMethod
        ? string.Empty
        : PaymentConfig.PaymentMethod switch
        {
            TecPaymentMethod.PercentagePerWork => Localizer[nameof(Resource.Pay_OfEachService)],
            TecPaymentMethod.FixedAmountPerWork => Localizer[nameof(Resource.Pay_PerService)],
            _ => Localizer[nameof(Resource.Pay_PerMonth)]
        };

    private string ValueLabel => PaymentConfig.PaymentMethod switch
    {
        TecPaymentMethod.PercentagePerWork => Localizer[nameof(Resource.Pay_Percentage)],
        TecPaymentMethod.FixedAmountPerWork => Localizer[nameof(Resource.Pay_Amount)],
        _ => Localizer[nameof(Resource.Pay_Salary)]
    };

    private string Example => PaymentConfig.PaymentMethod switch
    {
        TecPaymentMethod.PercentagePerWork => string.Format(
            Localizer[nameof(Resource.Pay_Example)],
            SampleService.ToString("N2"),
            (SampleService * PaymentConfig.PaymentValue / 100).ToString("N2")),
        TecPaymentMethod.FixedAmountPerWork => string.Format(
            Localizer[nameof(Resource.Pay_Example)],
            SampleService.ToString("N2"),
            PaymentConfig.PaymentValue.ToString("N2")),
        _ => Localizer[nameof(Resource.Pay_SalaryNote)]
    };
}
