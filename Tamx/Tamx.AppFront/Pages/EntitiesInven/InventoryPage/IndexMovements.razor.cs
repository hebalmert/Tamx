using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class IndexMovements
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService Enums { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid ProductId { get; set; }

    private const string BaseUrl = "api/v1/inventory";

    private List<InventoryMovementDTO>? Movements { get; set; }
    private InventorySummaryDTO? Summary { get; set; }
    private List<GuidItemModel>? Storages { get; set; }
    private List<IntItemModel>? MovementTypes { get; set; }
    private Guid? LoadedProductId { get; set; }

    //Por defecto los ultimos 30 dias
    private DateTime? DateFrom { get; set; } = DateTime.Today.AddDays(-29);
    private DateTime? DateTo { get; set; } = DateTime.Today;
    private Guid StorageId { get; set; }
    private int MovementType { get; set; }

    private int CurrentPage { get; set; } = 1;
    private int TotalPages { get; set; } = 1;
    private int TotalRecords { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var storages = await Repository.GetAsync<List<GuidItemModel>>($"{BaseUrl}/storagesCombo");
        if (await Responses.HandleErrorAsync(storages)) return;
        Storages = storages.Response;

        var types = await Repository.GetAsync<List<IntItemModel>>($"{BaseUrl}/movementTypesCombo");
        if (await Responses.HandleErrorAsync(types)) return;
        MovementTypes = types.Response;
    }

    //La misma pagina sirve para todo y para un producto: recarga si cambia
    protected override async Task OnParametersSetAsync()
    {
        if (LoadedProductId == ProductId) return;

        LoadedProductId = ProductId;
        Summary = null;
        Movements = null;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        await LoadSummaryAsync();
        await LoadMovementsAsync(1);
    }

    private async Task LoadSummaryAsync()
    {
        if (ProductId == Guid.Empty) return;

        var response = await Repository.GetAsync<InventorySummaryDTO>($"{BaseUrl}/summary?{FilterQuery()}");
        if (await Responses.HandleErrorAsync(response)) return;

        Summary = response.Response;
    }

    private async Task LoadMovementsAsync(int page)
    {
        CurrentPage = page;

        var response = await Repository.GetAsync<List<InventoryMovementDTO>>($"{BaseUrl}/movements?page={page}&recordsnumber=15&{FilterQuery()}");
        if (await Responses.HandleErrorAsync(response)) return;

        Movements = response.Response ?? [];
        TotalPages = GetHeader(response.HttpResponseMessage, "Totalpages");
        TotalRecords = GetHeader(response.HttpResponseMessage, "Counting");
    }

    //Las fechas viajan en UTC; el final es el comienzo del dia siguiente
    private string FilterQuery()
    {
        string query = $"movementtype={MovementType}";
        if (ProductId != Guid.Empty) query += $"&guidid={ProductId}";
        if (StorageId != Guid.Empty) query += $"&productstorageid={StorageId}";
        if (DateFrom is { } from) query += $"&datestart={ToUtc(from)}";
        if (DateTo is { } to) query += $"&dateend={ToUtc(to.AddDays(1))}";

        return query;
    }

    private static string ToUtc(DateTime localDate)
    {
        DateTime utc = DateTime.SpecifyKind(localDate, DateTimeKind.Local).ToUniversalTime();

        return Uri.EscapeDataString(utc.ToString("o", CultureInfo.InvariantCulture));
    }

    private static int GetHeader(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) && int.TryParse(values.FirstOrDefault(), out int number) ? number : 0;
    }

    private static DateTime? ParseDate(ChangeEventArgs args)
    {
        return DateTime.TryParseExact(args.Value?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    private async Task DateFromChangedAsync(ChangeEventArgs args)
    {
        DateFrom = ParseDate(args);
        await ReloadAsync();
    }

    private async Task DateToChangedAsync(ChangeEventArgs args)
    {
        DateTo = ParseDate(args);
        await ReloadAsync();
    }

    private async Task StorageChangedAsync(ChangeEventArgs args)
    {
        StorageId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        await ReloadAsync();
    }

    private async Task TypeChangedAsync(ChangeEventArgs args)
    {
        MovementType = int.TryParse(args.Value?.ToString(), out var type) ? type : 0;
        await ReloadAsync();
    }

    private async Task ShowDetailAsync(InventoryMovementDTO movement)
    {
        await Modal.ShowAsync(typeof(MovementDetail), new Dictionary<string, object>
        {
            { "Movement", movement }
        });
    }

    private void ProductSelected(GuidItemModel item)
    {
        Navigation.NavigateTo($"/inventory/movements/{item.Value}");
    }

    //Vuelve a la pantalla desde donde se entro: Movimientos o Inventario
    private async Task ReturnAsync()
    {
        await JS.InvokeVoidAsync("history.back");
    }
}
