using Tamx.Domain.EntitiesSoft;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

public partial class FormServiceClient
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IRepository _repository { get; set; } = null!;

    [Inject]
    private NavigationManager _navigationManager { get; set; } = null!;

    [Inject]
    private HttpResponseHandler _responseHandler { get; set; } = null!;

    [Parameter, EditorRequired]
    public ServiceClient ServiceClient { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private List<GuidItemModel>? Taxes;
    private decimal TaxRate;

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await _repository.GetAsync<List<GuidItemModel>>("/api/v1/taxes/loadCombo");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo("/servicecategories");
            return;
        }

        Taxes = responseHttp.Response;
        await LoadTaxRateAsync();
    }

    private async Task TaxChanged(ChangeEventArgs e)
    {
        if (Guid.TryParse(e.Value?.ToString(), out Guid selectedId))
        {
            ServiceClient.TaxId = selectedId;
            await LoadTaxRateAsync();
        }
    }

    //El porcentaje del impuesto escogido, para calcular impuesto y total
    private async Task LoadTaxRateAsync()
    {
        TaxRate = 0;

        if (ServiceClient.TaxId == Guid.Empty) return;

        var response = await _repository.GetAsync<Tax>($"api/v1/taxes/{ServiceClient.TaxId}");

        if (await _responseHandler.HandleErrorAsync(response)) return;

        TaxRate = response.Response?.Rate ?? 0;
    }

    //Se guarda el precio unitario sin impuesto; ganancia, impuesto y total salen de el
    private decimal TaxValue => Math.Round(ServiceClient.Price * TaxRate / 100, 2);

    private decimal Total => ServiceClient.Price + TaxValue;

    private decimal Gain => ProfitMargin.Percent(ServiceClient.Cost, ServiceClient.Price) is { } percent
        ? Math.Round(percent, 2)
        : 0;

    private void SetGain(decimal value)
    {
        ServiceClient.Price = ProfitMargin.Price(ServiceClient.Cost, value);
    }

    private void SetTotal(decimal value)
    {
        ServiceClient.Price = Math.Round(value / (1 + TaxRate / 100), 2);
    }
}
