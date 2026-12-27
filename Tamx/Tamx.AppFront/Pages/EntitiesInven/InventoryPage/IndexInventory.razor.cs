using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Pages.EntitiesInven.RemovalPage;
using Tamx.AppFront.Pages.EntitiesInven.TransferPage;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class IndexInventory
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private InventoryVoucher Voucher { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/inventory";

    private List<ProductStockDTO>? Stocks { get; set; }
    private List<GuidItemModel>? Storages { get; set; }
    private Guid StorageId { get; set; }
    private Guid ProductId { get; set; }
    private int CurrentPage { get; set; } = 1;
    private int TotalPages { get; set; } = 1;
    private int TotalRecords { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>($"{BaseUrl}/storagesCombo");
        if (await Responses.HandleErrorAsync(response)) return;
        Storages = response.Response;

        await LoadStocksAsync(1);
    }

    private async Task LoadStocksAsync(int page)
    {
        CurrentPage = page;

        string url = $"{BaseUrl}/stocks?page={page}&recordsnumber=15";
        if (StorageId != Guid.Empty) url += $"&productstorageid={StorageId}";
        if (ProductId != Guid.Empty) url += $"&guidid={ProductId}";

        var response = await Repository.GetAsync<List<ProductStockDTO>>(url);
        if (await Responses.HandleErrorAsync(response)) return;

        Stocks = response.Response ?? [];
        TotalPages = GetHeader(response.HttpResponseMessage, "Totalpages");
        TotalRecords = GetHeader(response.HttpResponseMessage, "Counting");
    }

    private static int GetHeader(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) && int.TryParse(values.FirstOrDefault(), out int number) ? number : 0;
    }

    private async Task StorageChangedAsync(ChangeEventArgs args)
    {
        StorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        await LoadStocksAsync(1);
    }

    private async Task ProductSelectedAsync(GuidItemModel item)
    {
        ProductId = item.Value;
        await LoadStocksAsync(1);
    }

    private async Task ProductClearedAsync()
    {
        ProductId = Guid.Empty;
        await LoadStocksAsync(1);
    }

    //Vistazo rapido; desde ahi se puede pasar a Movimientos
    private async Task ShowHistoryAsync(ProductStockDTO stock)
    {
        Dictionary<string, object> parameters = new()
        {
            { "ProductId", stock.ProductId },
            { "StorageId", stock.ProductStorageId },
            { "ProductName", stock.ProductName ?? string.Empty },
            { "StorageName", stock.StorageName ?? string.Empty },
            { "Stock", stock.Stock }
        };

        await Modal.ShowAsync(typeof(QuickHistory), parameters, result =>
        {
            if (result.Succeeded) Navigation.NavigateTo($"/inventory/movements/{stock.ProductId}");

            return Task.CompletedTask;
        });
    }

    //El modal abre con los datos de la fila
    private static Dictionary<string, object> RowParameters(ProductStockDTO stock) => new()
    {
        { "CategoryId", stock.ProductCategoryId },
        { "ProductId", stock.ProductId },
        { "StorageId", stock.ProductStorageId },
        { "ProductName", stock.ProductName ?? string.Empty },
        { "StorageName", stock.StorageName ?? string.Empty },
        { "Stock", stock.Stock }
    };

    private async Task ShowTransferAsync(ProductStockDTO stock)
    {
        await Modal.ShowAsync(typeof(CreateTransfer), RowParameters(stock), async result =>
        {
            if (result.Succeeded)
            {
                await LoadStocksAsync(CurrentPage);
                StateHasChanged();
                await Voucher.OfferAsync(Localizer[nameof(Resource.Inv_TransferDone)].Value, result.EntityId);
            }
        });
    }

    private async Task ShowWriteOffAsync(ProductStockDTO stock)
    {
        await Modal.ShowAsync(typeof(CreateRemoval), RowParameters(stock), async result =>
        {
            if (result.Succeeded)
            {
                await LoadStocksAsync(CurrentPage);
                StateHasChanged();
                await Voucher.OfferAsync(Localizer[nameof(Resource.Inv_WriteOffDone)].Value, result.EntityId);
            }
        });
    }
}
