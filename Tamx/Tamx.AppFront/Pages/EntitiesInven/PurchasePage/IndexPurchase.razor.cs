using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.PurchasePage;

public partial class IndexPurchase
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService Enums { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/purchases";

    private List<PurchaseListDTO>? Purchases { get; set; }
    private string Filter { get; set; } = string.Empty;
    private int CurrentPage { get; set; } = 1;
    private int TotalPages { get; set; }
    private int TotalRecords { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;

        var response = await Repository.GetAsync<List<PurchaseListDTO>>($"{BaseUrl}?page={page}&recordsnumber=15&filter={Uri.EscapeDataString(Filter)}");
        if (await Responses.HandleErrorAsync(response)) return;

        Purchases = response.Response ?? [];
        TotalPages = GetHeader(response.HttpResponseMessage, "Totalpages");
        TotalRecords = GetHeader(response.HttpResponseMessage, "Counting");
    }

    private static int GetHeader(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) && int.TryParse(values.FirstOrDefault(), out int number) ? number : 0;
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private static string StatusCss(PurchaseStatus status) => status switch
    {
        PurchaseStatus.Draft => "is-draft",
        PurchaseStatus.Completed => "is-on",
        _ => "is-out"
    };

    private void Open(Guid purchaseId)
    {
        Navigation.NavigateTo($"/purchases/{purchaseId}");
    }

    //Al crear el encabezado se pasa a cargar los productos
    private async Task ShowCreateAsync()
    {
        Dictionary<string, object> parameters = new() { { "Title", Localizer[nameof(Resource.Inv_NewPurchase)].Value } };

        await Modal.ShowAsync(typeof(CreatePurchase), parameters, result =>
        {
            if (result.Succeeded && result.EntityId is { } purchaseId) Open(purchaseId);

            return Task.CompletedTask;
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Inv_DeletePurchase)].Value,
            Text = Localizer[nameof(Resource.Inv_DeletePurchaseAsk)].Value,
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Inv_Delete)].Value,
            CancelButtonText = Localizer[nameof(Resource.Inv_Cancel)].Value
        });
        if (confirm.IsDismissed || confirm.Value != "true") return;

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");
        if (await Responses.HandleErrorAsync(response)) return;

        await LoadAsync(CurrentPage);
        await Alerts.FireAsync(Localizer[nameof(Resource.Inv_PurchaseDeleted)].Value, Localizer[nameof(Resource.Inv_DraftDeleted)].Value, SweetAlertIcon.Success);
    }
}
