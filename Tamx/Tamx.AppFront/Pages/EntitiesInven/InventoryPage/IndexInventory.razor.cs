using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;
using Tamx.AppFront.Helper;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class IndexInventory
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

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
}
