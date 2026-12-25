using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesInven.ProductStoragePage;

public partial class IndexProductStorage
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    private const string BaseUrl = "api/v1/productstorages";
    private const int PageSize = 15;

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    public List<ProductStorage>? Storages { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private Task SelectedPage(int page)
    {
        return LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;

        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter)
                ? string.Empty
                : $"&filter={Uri.EscapeDataString(Filter)}");

        var response = await Repository.GetAsync<List<ProductStorage>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        Storages = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component;
        Dictionary<string, object> parameters;

        if (isEdit)
        {
            component = typeof(EditProductStorage);
            parameters = new Dictionary<string, object>
            {
                { "Id", id! },
                { "Title", "Editar bodega" }
            };
        }
        else
        {
            component = typeof(CreateProductStorage);
            parameters = new Dictionary<string, object>
            {
                { "Title", "Nueva bodega" }
            };
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    isEdit ? "Bodega actualizada" : "Bodega creada",
                    isEdit
                        ? "La bodega fue actualizada correctamente."
                        : "La bodega fue creada correctamente.",
                    SweetAlertIcon.Success);
            }
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = "Eliminar bodega",
            Text = "¿Desea eliminar esta bodega?",
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = "Eliminar",
            CancelButtonText = "Cancelar"
        });

        if (confirm.IsDismissed || confirm.Value != "true")
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await LoadAsync(CurrentPage);
        await Alerts.FireAsync(
            "Bodega eliminada",
            "La bodega fue eliminada correctamente.",
            SweetAlertIcon.Success);
    }
}
