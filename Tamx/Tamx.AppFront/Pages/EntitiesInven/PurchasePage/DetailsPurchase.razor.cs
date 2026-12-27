using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.PurchasePage;

public partial class DetailsPurchase
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService Enums { get; set; } = null!;

    [Parameter] public Guid PurchaseId { get; set; }

    private const string BaseUrl = "api/v1/purchases";

    private Purchase? Purchase { get; set; }
    private PurchaseDetail Line { get; set; } = new() { Quantity = 1 };
    private string? LineProductName { get; set; }
    private int ProductBoxVersion { get; set; }
    private bool IsAddingLine { get; set; }
    private bool IsClosing { get; set; }

    private bool IsDraft => Purchase?.Status == PurchaseStatus.Draft;
    private bool IsEditingLine => Line.PurchaseDetailId != Guid.Empty;

    private string Subtitle => Purchase?.InvoiceNumber is null
        ? Purchase?.SupplierName ?? string.Empty
        : Localizer[nameof(Resource.Inv_SubtitleInvoice), Purchase.SupplierName, Purchase.InvoiceNumber!].Value;

    private decimal LineTotal => Math.Round(Line.Quantity * Line.UnitCost, 2) + Line.TaxAmount;

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<Purchase>($"{BaseUrl}/{PurchaseId}");

        if (await Responses.HandleErrorAsync(response))
        {
            ReturnToList();
            return;
        }

        Purchase = response.Response;
    }

    //El costo guardado del producto incluye impuesto y en la compra se escribe sin el
    private async Task ProductSelectedAsync(GuidItemModel item)
    {
        var response = await Repository.GetAsync<Product>($"api/v1/products/{item.Value}");
        if (await Responses.HandleErrorAsync(response)) return;

        Product product = response.Response!;
        decimal rate = product.Tax?.Rate ?? 0;

        Line.ProductId = product.ProductId;
        Line.TaxRate = rate;
        Line.UnitCost = Math.Round(product.Cost / (1 + rate / 100), 2);
    }

    private void EditLine(PurchaseDetail item)
    {
        if (!IsDraft) return;

        LineProductName = item.Product?.Name;
        Line = new PurchaseDetail
        {
            PurchaseDetailId = item.PurchaseDetailId,
            PurchaseId = item.PurchaseId,
            ProductId = item.ProductId,
            Quantity = item.Quantity,
            UnitCost = item.UnitCost,
            TaxRate = item.TaxRate
        };
    }

    private void ResetLine()
    {
        Line = new PurchaseDetail { Quantity = 1 };
        ProductBoxVersion++;
    }

    private async Task SaveLineAsync()
    {
        if (IsAddingLine) return;

        if (Line.ProductId == Guid.Empty || Line.Quantity <= 0)
        {
            await Alerts.FireAsync(Localizer[nameof(Resource.Inv_MissingData)].Value, Localizer[nameof(Resource.Inv_SelectProductQuantity)].Value, SweetAlertIcon.Warning);
            return;
        }

        IsAddingLine = true;
        try
        {
            Line.PurchaseId = PurchaseId;
            var response = IsEditingLine
                ? await Repository.PutAsync($"{BaseUrl}/details", Line)
                : await Repository.PostAsync($"{BaseUrl}/details", Line);

            if (await Responses.HandleErrorAsync(response)) return;

            ResetLine();
            await LoadAsync();
        }
        finally
        {
            IsAddingLine = false;
        }
    }

    private async Task DeleteLineAsync(Guid detailId)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Inv_RemoveProduct)].Value,
            Text = Localizer[nameof(Resource.Inv_RemoveProductAsk)].Value,
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Inv_Remove)].Value,
            CancelButtonText = Localizer[nameof(Resource.Inv_Cancel)].Value
        });
        if (confirm.IsDismissed || confirm.Value != "true") return;

        var response = await Repository.DeleteAsync($"{BaseUrl}/details/{detailId}");
        if (await Responses.HandleErrorAsync(response)) return;

        ResetLine();
        await LoadAsync();
    }

    private async Task ShowEditHeaderAsync()
    {
        Dictionary<string, object> parameters = new() { { "Title", Localizer[nameof(Resource.Inv_EditPurchase)].Value }, { "Id", PurchaseId } };

        await Modal.ShowAsync(typeof(EditPurchase), parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync();
                StateHasChanged();
            }
        });
    }

    private async Task CompleteAsync()
    {
        if (!IsDraft || IsClosing) return;

        var confirmation = await Alerts.FireAsync(new SweetAlertOptions { Title = Localizer[nameof(Resource.Inv_ClosePurchase)].Value, Text = Localizer[nameof(Resource.Inv_CloseAsk)].Value, Icon = SweetAlertIcon.Question, ShowCancelButton = true });
        if (confirmation.IsDismissed || confirmation.Value != "true") return;

        var prices = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Inv_UpdatePrices)].Value,
            Text = Localizer[nameof(Resource.Inv_UpdatePricesText)].Value,
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Inv_YesUpdate)].Value,
            CancelButtonText = Localizer[nameof(Resource.Inv_NoKeep)].Value
        });

        //Cerrar el aviso con Esc o tocando fuera no cierra la compra
        bool updatePrices = prices.Value == "true";
        if (!updatePrices && prices.Dismiss != DismissReason.Cancel) return;

        IsClosing = true;
        try
        {
            var response = await Repository.PostAsync($"{BaseUrl}/{PurchaseId}/complete?updatePrices={updatePrices}", new { });
            if (await Responses.HandleErrorAsync(response)) return;

            await LoadAsync();
            await Alerts.FireAsync(Localizer[nameof(Resource.Inv_PurchaseClosed)].Value, Localizer[nameof(Resource.Inv_PurchaseClosedText)].Value, SweetAlertIcon.Success);
        }
        finally
        {
            IsClosing = false;
        }
    }

    private void ReturnToList()
    {
        Navigation.NavigateTo("/purchases");
    }
}
