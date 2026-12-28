using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayroll.PayrollPage;

public partial class PayrollSettings
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    private const string BaseUrl = "api/v1/payroll/settings";

    private PayrollSettingDTO Model = new();
    private bool IsSaving;

    private (PayrollFrequency Value, string Name, string Icon)[] Frequencies =>
    [
        (PayrollFrequency.Weekly, Localizer[nameof(Resource.Payroll_Weekly)], "fa fa-calendar-week"),
        (PayrollFrequency.Biweekly, Localizer[nameof(Resource.Payroll_Biweekly)], "fa fa-calendar-days"),
        (PayrollFrequency.Monthly, Localizer[nameof(Resource.Payroll_Monthly)], "fa fa-calendar")
    ];

    private (DayOfWeek Value, string Name)[] PayDays =>
    [
        (DayOfWeek.Friday, Localizer[nameof(Resource.Payroll_Friday)]),
        (DayOfWeek.Saturday, Localizer[nameof(Resource.Payroll_Saturday)])
    ];

    private string PaymentsPerMonth => Model.Frequency switch
    {
        PayrollFrequency.Weekly => "4 - 5",
        PayrollFrequency.Biweekly => "2",
        PayrollFrequency.Monthly => "1",
        _ => "-"
    };

    private string Hint => Model.Frequency switch
    {
        PayrollFrequency.Weekly => Localizer[nameof(Resource.Payroll_WeeklyHint)],
        PayrollFrequency.Biweekly => Localizer[nameof(Resource.Payroll_BiweeklyHint)],
        PayrollFrequency.Monthly => Localizer[nameof(Resource.Payroll_MonthlyHint)],
        _ => string.Empty
    };

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<PayrollSettingDTO>(BaseUrl);
        if (await Responses.HandleErrorAsync(response)) return;

        Model = response.Response!;
    }

    private async Task SaveAsync()
    {
        if (IsSaving || !Model.IsComplete) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync(BaseUrl, Model);
            if (await Responses.HandleErrorAsync(response)) return;

            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Return() => Modal.CloseAsync(ModalResult.Cancel());
}
