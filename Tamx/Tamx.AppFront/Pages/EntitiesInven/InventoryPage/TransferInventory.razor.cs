using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class TransferInventory
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    private const string BaseUrl = "api/v1/inventory/transfer";

    private InventoryTransferDTO Model { get; set; } = new();
    private List<ProductCategory> Categories { get; set; } = [];
    private List<Product> Products { get; set; } = [];
    private List<ProductStorage> Storages { get; set; } = [];
    private Guid SelectedCategoryId { get; set; }
    private bool IsSaving { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var storageResponse = await Repository.GetAsync<List<ProductStorage>>("api/v1/productstorages/loadCombo");
        if (storageResponse.Response != null) Storages = storageResponse.Response;
        var categoryResponse = await Repository.GetAsync<List<ProductCategory>>("api/v1/productcategories/loadCombo");
        if (categoryResponse.Response != null) Categories = categoryResponse.Response;
    }

    private async Task CategoryChangedAsync(ChangeEventArgs args)
    {
        SelectedCategoryId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        Products = [];
        Model.ProductId = Guid.Empty;
        if (SelectedCategoryId == Guid.Empty) return;
        var response = await Repository.GetAsync<List<Product>>($"api/v1/products/loadCombo/{SelectedCategoryId}");
        if (response.Response != null) Products = response.Response;
    }

    private void ProductChanged(ChangeEventArgs args)
    {
        Model.ProductId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
    }

    private void FromStorageChanged(ChangeEventArgs args)
    {
        Model.FromProductStorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
    }

    private void ToStorageChanged(ChangeEventArgs args)
    {
        Model.ToProductStorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
    }

    private async Task SaveAsync()
    {
        if (IsSaving) return;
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

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
