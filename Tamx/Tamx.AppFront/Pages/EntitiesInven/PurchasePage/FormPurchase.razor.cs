using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Components;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.PurchasePage;

public partial class FormPurchase
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    [Parameter, EditorRequired] public Purchase Purchase { get; set; } = null!;
    [Parameter] public bool IsSaving { get; set; }
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }

    private List<GuidItemModel>? Suppliers { get; set; }
    private List<GuidItemModel>? Storages { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var suppliers = await Repository.GetAsync<List<GuidItemModel>>("api/v1/suppliers/loadCombo");
        if (await Responses.HandleErrorAsync(suppliers)) return;
        Suppliers = suppliers.Response;

        var storages = await Repository.GetAsync<List<GuidItemModel>>("api/v1/purchases/storagesCombo");
        if (await Responses.HandleErrorAsync(storages)) return;
        Storages = storages.Response;
    }

    private void SupplierChanged(ChangeEventArgs args)
    {
        Purchase.SupplierId = Guid.TryParse(args.Value?.ToString(), out var id) && id != Guid.Empty ? id : null;
    }

    private void StorageChanged(ChangeEventArgs args)
    {
        Purchase.ProductStorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
    }
}
