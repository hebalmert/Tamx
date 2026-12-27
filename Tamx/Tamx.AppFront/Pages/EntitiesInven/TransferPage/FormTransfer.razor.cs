using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.TransferPage;

public partial class FormTransfer
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    [Parameter, EditorRequired] public InventoryTransferDTO Model { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter] public bool IsSaving { get; set; }

    //Vienen solo cuando se abre desde una fila de Inventario
    [Parameter] public Guid CategoryId { get; set; }
    [Parameter] public string? ProductName { get; set; }
    [Parameter] public string? StorageName { get; set; }
    [Parameter] public decimal Stock { get; set; }

    private const string BaseUrl = "api/v1/inventory";

    //Lo que guarda la base de datos para el motivo
    private const int ReasonLength = 250;

    private bool IsLocked { get; set; }
    private List<GuidItemModel>? Sources { get; set; }
    private List<GuidItemModel>? Storages { get; set; }
    private List<ProductCategory>? Categories { get; set; }
    private string? SelectedProduct { get; set; }
    private string? SelectedStorage { get; set; }
    private string? CategoryName { get; set; }
    private decimal Available { get; set; }
    private decimal TargetStock { get; set; }

    private string TargetName => Storages?.FirstOrDefault(item => item.Value == Model.ToProductStorageId)?.Name ?? string.Empty;

    protected override async Task OnInitializedAsync()
    {
        IsLocked = Model.ProductId != Guid.Empty;
        SelectedProduct = ProductName;
        SelectedStorage = StorageName;
        Available = Stock;

        var categories = await Repository.GetAsync<List<ProductCategory>>("api/v1/productcategories/loadCombo");
        if (await Responses.HandleErrorAsync(categories)) return;
        Categories = categories.Response;
        CategoryName = FindCategory(CategoryId);

        await LoadTargetsAsync();

        if (IsLocked) return;

        var sources = await Repository.GetAsync<List<GuidItemModel>>($"{BaseUrl}/targetStoragesCombo/{Guid.Empty}");
        if (await Responses.HandleErrorAsync(sources)) return;
        Sources = sources.Response;
    }

    //Al cambiar de bodega se vuelve a escoger el producto
    private async Task SourceChangedAsync(ChangeEventArgs args)
    {
        Model.FromProductStorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        SelectedStorage = Sources?.FirstOrDefault(item => item.Value == Model.FromProductStorageId && item.Value != Guid.Empty)?.Name;
        ClearProduct();
        Model.ToProductStorageId = Guid.Empty;
        TargetStock = 0;
        await LoadTargetsAsync();
    }

    private async Task ProductSelectedAsync(GuidItemModel product)
    {
        Model.ProductId = product.Value;
        SelectedProduct = product.Name;
        Model.ToProductStorageId = Guid.Empty;
        TargetStock = 0;

        ProductStockDTO? row = await GetStockAsync(Model.FromProductStorageId);
        Available = row?.Stock ?? 0;
        CategoryName = FindCategory(row?.ProductCategoryId ?? Guid.Empty);
    }

    private void ClearProduct()
    {
        Model.ProductId = Guid.Empty;
        SelectedProduct = null;
        CategoryName = null;
        Available = 0;
    }

    //Destinos: las bodegas activas menos la de origen
    private async Task LoadTargetsAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>($"{BaseUrl}/targetStoragesCombo/{Model.FromProductStorageId}");
        if (await Responses.HandleErrorAsync(response)) return;

        Storages = response.Response;
    }

    //Al escoger destino se consulta cuanto hay alli, para mostrar como queda
    private async Task TargetChangedAsync(ChangeEventArgs args)
    {
        Model.ToProductStorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        TargetStock = 0;
        if (Model.ToProductStorageId == Guid.Empty || Model.ProductId == Guid.Empty) return;

        TargetStock = (await GetStockAsync(Model.ToProductStorageId))?.Stock ?? 0;
    }

    private async Task<ProductStockDTO?> GetStockAsync(Guid storageId)
    {
        var response = await Repository.GetAsync<List<ProductStockDTO>>($"{BaseUrl}/stocks?page=1&recordsnumber=1&productstorageid={storageId}&guidid={Model.ProductId}");
        if (await Responses.HandleErrorAsync(response)) return null;

        return response.Response?.FirstOrDefault();
    }

    private string? FindCategory(Guid categoryId)
    {
        return Categories?.FirstOrDefault(item => item.ProductCategoryId == categoryId && categoryId != Guid.Empty)?.Name;
    }
}
