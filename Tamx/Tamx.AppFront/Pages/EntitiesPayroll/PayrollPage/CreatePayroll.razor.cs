using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayroll.PayrollPage;

public partial class CreatePayroll
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Inject] private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    //Sin ninguna marcada: hay que escogerla
    private PaymentMethod Method;
    private List<IntItemModel> PaymentMethods = [];

    private PayrollPreviewDTO? Preview;
    private DateTime Date = DateTime.Today;
    private bool IsSaving;

    //Las mismas reglas del servidor, explicadas antes de generar
    private string? Problem
    {
        get
        {
            if (Preview is null) return null;
            if (!Enum.IsDefined(Preview.Frequency)) return Localizer[nameof(Resource.Payroll_NeedSetting)];
            if (Preview.AlreadyGenerated) return Localizer[nameof(Resource.Payroll_AlreadyGenerated)];
            if (Preview.Lines.Count == 0) return Localizer[nameof(Resource.Payroll_NoEmployees)];
            return null;
        }
    }

    protected override Task OnInitializedAsync()
    {
        PaymentMethods = EnumMultilLanguage
            .GetEnumSelectList<PaymentMethod>()
            .Where(item => Enum.IsDefined((PaymentMethod)item.Value))
            .ToList();

        return LoadAsync();
    }

    private static string MethodIcon(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "fa fa-money-bill",
        PaymentMethod.Card => "fa fa-credit-card",
        PaymentMethod.Transfer => "fa fa-building-columns",
        PaymentMethod.Check => "fa fa-money-check",
        _ => "fa fa-ellipsis"
    };

    private Task PreviousAsync()
    {
        Date = Preview!.StartDate.AddDays(-1);
        return LoadAsync();
    }

    private Task NextAsync()
    {
        Date = Preview!.EndDate.AddDays(1);
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        var response = await _repository.GetAsync<PayrollPreviewDTO>($"api/v1/payroll/preview?date={Date:yyyy-MM-dd}");
        if (await _responseHandler.HandleErrorAsync(response)) return;

        Preview = response.Response;
    }

    private async Task Generate()
    {
        if (IsSaving || Preview is null || Problem is not null || !Enum.IsDefined(Method)) return;
        IsSaving = true;

        try
        {
            var response = await _repository.PostAsync("api/v1/payroll/generate", new PayrollGenerateDTO { Date = Date, PaymentMethod = Method });
            if (await _responseHandler.HandleErrorAsync(response)) return;

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Return() => _modalService.CloseAsync(ModalResult.Cancel());
}
