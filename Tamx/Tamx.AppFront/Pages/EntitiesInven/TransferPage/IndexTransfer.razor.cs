using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.TransferPage;

public partial class IndexTransfer
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private InventoryVoucher Voucher { get; set; } = null!;

    private const string BaseUrl = "api/v1/inventory/transfers";

    private List<InventoryDocumentDTO>? Documents { get; set; }
    private string Filter { get; set; } = string.Empty;

    //Por defecto los ultimos 30 dias
    private DateTime? DateFrom { get; set; } = DateTime.Today.AddDays(-29);
    private DateTime? DateTo { get; set; } = DateTime.Today;

    private int CurrentPage { get; set; } = 1;
    private int TotalPages { get; set; } = 1;
    private int TotalRecords { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadDocumentsAsync(1);
    }

    private async Task ReloadAsync()
    {
        await LoadDocumentsAsync(1);
    }

    private async Task LoadDocumentsAsync(int page)
    {
        CurrentPage = page;

        string url = $"{BaseUrl}?page={page}&recordsnumber=15{DateFilter.Query(DateFrom, DateTo)}";
        if (!string.IsNullOrWhiteSpace(Filter)) url += $"&filter={Uri.EscapeDataString(Filter.Trim())}";

        var response = await Repository.GetAsync<List<InventoryDocumentDTO>>(url);
        if (await Responses.HandleErrorAsync(response)) return;

        Documents = response.Response ?? [];
        TotalPages = GetHeader(response.HttpResponseMessage, "Totalpages");
        TotalRecords = GetHeader(response.HttpResponseMessage, "Counting");
    }

    private static int GetHeader(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) && int.TryParse(values.FirstOrDefault(), out int number) ? number : 0;
    }

    private async Task DateFromChangedAsync(ChangeEventArgs args)
    {
        DateFrom = DateFilter.Parse(args);
        await ReloadAsync();
    }

    private async Task DateToChangedAsync(ChangeEventArgs args)
    {
        DateTo = DateFilter.Parse(args);
        await ReloadAsync();
    }

    private async Task ShowCreateAsync()
    {
        await Modal.ShowAsync(typeof(CreateTransfer), new Dictionary<string, object>(), async result =>
        {
            if (result.Succeeded)
            {
                await ReloadAsync();
                StateHasChanged();
                await Voucher.OfferAsync(Localizer[nameof(Resource.Inv_TransferDone)].Value, result.EntityId);
            }
        });
    }

    private async Task ShowDetailAsync(InventoryDocumentDTO document)
    {
        await Modal.ShowAsync(typeof(TransferDetail), new Dictionary<string, object>
        {
            { "Document", document }
        });
    }
}
