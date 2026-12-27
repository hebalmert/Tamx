using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.SupplierPage;

public partial class IndexSupplier
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/suppliers";

    private List<SupplierListDTO>? Suppliers { get; set; }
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

        var response = await Repository.GetAsync<List<SupplierListDTO>>($"{BaseUrl}?page={page}&recordsnumber=15&filter={Uri.EscapeDataString(Filter)}");
        if (await Responses.HandleErrorAsync(response)) return;

        Suppliers = response.Response ?? [];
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

    //Sin id crea; con id edita
    private async Task ShowModalAsync(Guid? id = null)
    {
        Type component = id is null ? typeof(CreateSupplier) : typeof(EditSupplier);
        Dictionary<string, object> parameters = new() { { "Title", id is null ? Localizer[nameof(Resource.Inv_NewSupplier)].Value : Localizer[nameof(Resource.Inv_EditSupplier)].Value } };
        if (id is not null) parameters.Add("Id", id.Value);

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                StateHasChanged();
                await Alerts.FireAsync(Localizer[nameof(Resource.Inv_SupplierSaved)].Value, Localizer[nameof(Resource.Inv_Saved)].Value, SweetAlertIcon.Success);
            }
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Inv_DeleteSupplier)].Value,
            Text = Localizer[nameof(Resource.Inv_DeleteSupplierAsk)].Value,
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Inv_Delete)].Value,
            CancelButtonText = Localizer[nameof(Resource.Inv_Cancel)].Value
        });
        if (confirm.IsDismissed || confirm.Value != "true") return;

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");
        if (await Responses.HandleErrorAsync(response)) return;

        await LoadAsync(CurrentPage);
        await Alerts.FireAsync(Localizer[nameof(Resource.Inv_SupplierDeleted)].Value, Localizer[nameof(Resource.Inv_SupplierDeletedText)].Value, SweetAlertIcon.Success);
    }
}
