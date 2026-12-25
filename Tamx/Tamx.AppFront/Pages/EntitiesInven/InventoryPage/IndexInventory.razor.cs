using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class IndexInventory
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;

    private List<ProductStock>? Stocks { get; set; }
    private List<InventoryMovement>? Movements { get; set; }
    private int StockPage { get; set; } = 1;
    private int MovementPage { get; set; } = 1;
    private int StockPages { get; set; } = 1;
    private int MovementPages { get; set; } = 1;
    private string Filter { get; set; } = string.Empty;

    protected override async Task OnInitializedAsync()
    {
        await LoadStocksAsync(1);
        await LoadMovementsAsync(1);
    }

    private async Task SetFilterAsync(string value)
    {
        Filter = value;
        await LoadStocksAsync(1);
        await LoadMovementsAsync(1);
    }

    private async Task LoadStocksAsync(int page)
    {
        StockPage = page;
        var response = await Repository.GetAsync<List<ProductStock>>($"api/v1/inventory/stocks?page={page}&recordsnumber=15&filter={Uri.EscapeDataString(Filter)}");
        if (!await Responses.HandleErrorAsync(response))
        {
            Stocks = response.Response ?? [];
            StockPages = GetTotalPages(response.HttpResponseMessage);
        }
    }

    private async Task LoadMovementsAsync(int page)
    {
        MovementPage = page;
        var response = await Repository.GetAsync<List<InventoryMovement>>($"api/v1/inventory/movements?page={page}&recordsnumber=15&filter={Uri.EscapeDataString(Filter)}");
        if (!await Responses.HandleErrorAsync(response))
        {
            Movements = response.Response ?? [];
            MovementPages = GetTotalPages(response.HttpResponseMessage);
        }
    }

    private static int GetTotalPages(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Totalpages", out var values) && int.TryParse(values.FirstOrDefault(), out int pages) ? pages : 1;
    }

    private async Task ShowTransferAsync()
    {
        await Modal.ShowAsync(typeof(TransferInventory), new Dictionary<string, object>(), async result =>
        {
            if (result.Succeeded)
            {
                await ReloadAsync();
                await Alerts.FireAsync("Traslado realizado", "El inventario se trasladó correctamente entre las bodegas.", SweetAlertIcon.Success);
            }
        });
    }

    private async Task ShowWriteOffAsync()
    {
        await Modal.ShowAsync(typeof(WriteOffInventory), new Dictionary<string, object>(), async result =>
        {
            if (result.Succeeded)
            {
                await ReloadAsync();
                await Alerts.FireAsync("Baja realizada", "El producto se dio de baja del inventario correctamente.", SweetAlertIcon.Success);
            }
        });
    }

    private async Task ReloadAsync()
    {
        await LoadStocksAsync(StockPage);
        await LoadMovementsAsync(1);
    }
}
