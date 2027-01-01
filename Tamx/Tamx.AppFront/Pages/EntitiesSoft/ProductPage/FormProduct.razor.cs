using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.AppFront.Helper;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.ProductPage;

public partial class FormProduct
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Parameter, EditorRequired]
    public Product Product { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private List<GuidItemModel>? Taxes { get; set; }
    private decimal TaxRate;
    private int SelectedTab = 1;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>("api/v1/taxes/loadCombo");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/productcategories");
            return;
        }

        Taxes = response.Response;
        await LoadTaxRateAsync();
    }

    private async Task TaxChanged(ChangeEventArgs eventArgs)
    {
        Product.TaxId = Guid.TryParse(eventArgs.Value?.ToString(), out Guid taxId)
            && taxId != Guid.Empty
                ? taxId
                : null;

        await LoadTaxRateAsync();
    }

    //El porcentaje del impuesto escogido, para calcular lo que se muestra en cada tab
    private async Task LoadTaxRateAsync()
    {
        TaxRate = 0;

        if (Product.TaxId is null) return;

        var response = await Repository.GetAsync<Tax>($"api/v1/taxes/{Product.TaxId}");

        if (await Responses.HandleErrorAsync(response)) return;

        TaxRate = response.Response?.Rate ?? 0;
    }

    //Precios: se guarda el unitario sin impuesto; ganancia, impuesto y total salen de el
    //Sumar 0.00m hace que se muestren siempre dos decimales
    private decimal UnitPrice => (SelectedTab switch
    {
        2 => Product.Price2,
        3 => Product.Price3,
        _ => Product.Price
    }) + 0.00m;

    private decimal TaxValue => Math.Round(UnitPrice * TaxRate / 100, 2);

    private decimal Total => UnitPrice + TaxValue;

    //La ganancia es sobre el costo del producto
    private decimal Gain => Product.Cost > 0 && UnitPrice > 0
        ? Math.Round((UnitPrice / Product.Cost - 1) * 100, 2) + 0.00m
        : 0.00m;

    private void SelectTab(int tab)
    {
        SelectedTab = tab;
    }

    private void SetUnitPrice(decimal value)
    {
        switch (SelectedTab)
        {
            case 2:
                Product.Price2 = value;
                break;
            case 3:
                Product.Price3 = value;
                break;
            default:
                Product.Price = value;
                break;
        }
    }

    private void SetGain(decimal value)
    {
        SetUnitPrice(Math.Round(Product.Cost * (1 + value / 100), 2));
    }

    private void SetTotal(decimal value)
    {
        SetUnitPrice(Math.Round(value / (1 + TaxRate / 100), 2));
    }

    private void OnImage1Selected(string base64)
    {
        Product.ImgBase64_1 = base64;
    }

    private void OnImage2Selected(string base64)
    {
        Product.ImgBase64_2 = base64;
    }
}
