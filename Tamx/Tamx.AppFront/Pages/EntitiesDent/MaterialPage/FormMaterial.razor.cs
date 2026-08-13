using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.AppFront.Helper;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.MaterialPage;

public partial class FormMaterial
{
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

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>("api/v1/taxes/loadCombo");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/productcategories");
            return;
        }

        Taxes = response.Response;
    }

    private void TaxChanged(ChangeEventArgs eventArgs)
    {
        Product.TaxId = Guid.TryParse(eventArgs.Value?.ToString(), out Guid taxId)
            && taxId != Guid.Empty
                ? taxId
                : null;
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
