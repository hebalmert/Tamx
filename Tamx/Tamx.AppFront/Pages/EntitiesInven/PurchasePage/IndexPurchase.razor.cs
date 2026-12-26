using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Tamx.AppFront.Pages.EntitiesInven.PurchasePage;

public partial class IndexPurchase
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    private Purchase PurchaseModel { get; set; } = new() { PurchaseDate = DateTime.Today };
    private PurchaseDetail DetailModel { get; set; } = new() { Quantity = 1 };
    private Purchase? CurrentPurchase { get; set; }
    private List<ProductStorage>? Storages { get; set; }
    private List<ProductCategory>? Categories { get; set; }
    private List<Product>? Products { get; set; }
    private List<Purchase>? Purchases { get; set; }
    private Guid SelectedCategoryId { get; set; }
    private string Filter { get; set; } = string.Empty;
    private int CurrentPage { get; set; } = 1;
    private int TotalPages { get; set; }
    private bool IsSaving { get; set; }
    private bool IsAddingDetail { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var storageResponse = await Repository.GetAsync<List<ProductStorage>>("api/v1/productstorages/loadCombo");
        Storages = storageResponse.Response ?? [];
        var categoryResponse = await Repository.GetAsync<List<ProductCategory>>("api/v1/productcategories/loadCombo");
        Categories = categoryResponse.Response ?? [];
        await LoadPurchasesAsync();
    }

    private async Task CreatePurchaseAsync()
    {
        if (IsSaving) return;
        IsSaving = true;
        try
        {
            var response = await Repository.PostAsync<Purchase, Purchase>("api/v1/purchases", PurchaseModel);
            if (!await Responses.HandleErrorAsync(response))
            {
                CurrentPurchase = response.Response;
                await ReloadPurchaseAsync();
                await LoadPurchasesAsync(CurrentPage);
            }
        }
        finally { IsSaving = false; }
    }

    private async Task CategoryChangedAsync(ChangeEventArgs args)
    {
        SelectedCategoryId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        Products = null;
        DetailModel.ProductId = Guid.Empty;
        if (SelectedCategoryId == Guid.Empty)
        {
            Products = [];
            return;
        }

        var response = await Repository.GetAsync<List<Product>>($"api/v1/products/loadCombo/{SelectedCategoryId}");
        Products = response.Response ?? [];
    }

    private void ProductChanged(ChangeEventArgs args)
    {
        DetailModel.ProductId = Guid.TryParse(args.Value?.ToString(), out var id) ? id : Guid.Empty;
        var product = Products?.FirstOrDefault(item => item.ProductId == DetailModel.ProductId);
        if (product != null) DetailModel.UnitCost = product.Cost;
    }

    private async Task AddDetailAsync()
    {
        if (CurrentPurchase == null || IsAddingDetail) return;
        IsAddingDetail = true;
        try { DetailModel.PurchaseId = CurrentPurchase.PurchaseId; var response = await Repository.PostAsync("api/v1/purchases/details", DetailModel); if (!await Responses.HandleErrorAsync(response)) { await ReloadPurchaseAsync(); DetailModel = new PurchaseDetail { Quantity = 1 }; } }
        finally { IsAddingDetail = false; }
    }

    private async Task CompleteAsync()
    {
        if (CurrentPurchase == null || CurrentPurchase.Status != PurchaseStatus.Draft || IsSaving) return;
        var confirmation = await Alerts.FireAsync(new SweetAlertOptions { Title = "Cerrar compra", Text = "Esta acción ingresará el inventario y no se puede revertir desde esta pantalla.", Icon = SweetAlertIcon.Question, ShowCancelButton = true });
        if (confirmation.IsDismissed || confirmation.Value != "true") return;

        var prices = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = "¿Actualizar precios de venta?",
            Text = "Los precios unitarios se recalculan con el nuevo costo y el porcentaje de ganancia de cada producto.",
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = "Sí, actualizar",
            CancelButtonText = "No, dejar precios"
        });

        //Cerrar el aviso con Esc o tocando fuera no cierra la compra
        bool updatePrices = prices.Value == "true";
        if (!updatePrices && prices.Dismiss != DismissReason.Cancel) return;

        IsSaving = true;
        try
        {
            var response = await Repository.PostAsync($"api/v1/purchases/{CurrentPurchase.PurchaseId}/complete?updatePrices={updatePrices}", new { });
            if (!await Responses.HandleErrorAsync(response))
            {
                StartNewPurchase();
                await LoadPurchasesAsync(CurrentPage);
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task CancelAsync()
    {
        if (CurrentPurchase == null || CurrentPurchase.Status != PurchaseStatus.Draft || IsSaving) return;
        var confirmation = await Alerts.FireAsync(new SweetAlertOptions { Title = "Cancelar compra", Text = "La compra quedará cancelada y no ingresará inventario.", Icon = SweetAlertIcon.Question, ShowCancelButton = true });
        if (confirmation.IsDismissed || confirmation.Value != "true") return;
        IsSaving = true;
        try
        {
        var response = await Repository.PostAsync($"api/v1/purchases/{CurrentPurchase.PurchaseId}/cancel", new { });
            if (!await Responses.HandleErrorAsync(response))
            {
                StartNewPurchase();
                await LoadPurchasesAsync(CurrentPage);
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task ReloadPurchaseAsync()
    {
        if (CurrentPurchase == null) return;
        var response = await Repository.GetAsync<Purchase>($"api/v1/purchases/{CurrentPurchase.PurchaseId}");
        if (!await Responses.HandleErrorAsync(response)) CurrentPurchase = response.Response;
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadPurchasesAsync();
    }

    private Task SelectedPageAsync(int page)
    {
        return LoadPurchasesAsync(page);
    }

    private async Task LoadPurchasesAsync(int page = 1)
    {
        CurrentPage = page;
        string url = $"api/v1/purchases?page={page}&recordsnumber=15";
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Uri.EscapeDataString(Filter)}";
        }

        var response = await Repository.GetAsync<List<Purchase>>(url);
        if (await Responses.HandleErrorAsync(response))
        {
            Purchases = [];
            return;
        }

        Purchases = response.Response ?? [];
        string? totalPages = response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault();
        TotalPages = int.TryParse(totalPages, out int parsedTotalPages) ? parsedTotalPages : 0;
    }

    private async Task OpenPurchaseAsync(Guid purchaseId)
    {
        var response = await Repository.GetAsync<Purchase>($"api/v1/purchases/{purchaseId}");
        if (!await Responses.HandleErrorAsync(response))
        {
            CurrentPurchase = response.Response;
            DetailModel = new PurchaseDetail { Quantity = 1 };
            SelectedCategoryId = Guid.Empty;
            Products = [];
        }
    }

    private void StartNewPurchase()
    {
        CurrentPurchase = null;
        PurchaseModel = new Purchase { PurchaseDate = DateTime.Today };
        DetailModel = new PurchaseDetail { Quantity = 1 };
        SelectedCategoryId = Guid.Empty;
        Products = [];
    }
}
