using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesInven.ProductStoragePage;

public partial class IndexProductStorage
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;

    private const string BaseUrl = "api/v1/productstorages";
    private List<ProductStorage>? Storages { get; set; }
    private ProductStorage Model { get; set; } = new() { Active = true };
    private string Filter { get; set; } = string.Empty;
    private int CurrentPage { get; set; } = 1;
    private int TotalPages { get; set; } = 1;
    private bool IsSaving { get; set; }

    protected override Task OnInitializedAsync() => LoadAsync(1);

    private async Task LoadAsync(int page)
    {
        CurrentPage = page;
        var response = await Repository.GetAsync<List<ProductStorage>>($"{BaseUrl}?page={page}&recordsnumber=15&filter={Uri.EscapeDataString(Filter)}");
        if (!await Responses.HandleErrorAsync(response))
        {
            Storages = response.Response ?? [];
            TotalPages = response.HttpResponseMessage.Headers.TryGetValues("Totalpages", out var values) && int.TryParse(values.FirstOrDefault(), out int pages) ? pages : 1;
        }
    }

    private async Task SetFilterAsync(string value)
    {
        Filter = value;
        await LoadAsync(1);
    }

    private void Edit(ProductStorage item)
    {
        Model = new ProductStorage { ProductStorageId = item.ProductStorageId, StorageName = item.StorageName, Active = item.Active };
    }

    private async Task NewAsync()
    {
        Model = new ProductStorage { Active = true };
        await InvokeAsync(StateHasChanged);
    }

    private async Task SaveAsync()
    {
        if (IsSaving) return;
        IsSaving = true;
        try
        {
            var response = Model.ProductStorageId == Guid.Empty ? await Repository.PostAsync(BaseUrl, Model) : await Repository.PutAsync(BaseUrl, Model);
            if (!await Responses.HandleErrorAsync(response))
            {
                await NewAsync();
                await LoadAsync(CurrentPage);
            }
        }
        finally { IsSaving = false; }
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirmation = await Alerts.FireAsync(new SweetAlertOptions { Title = "Eliminar bodega", Text = "¿Desea eliminar esta bodega?", Icon = SweetAlertIcon.Question, ShowCancelButton = true });
        if (confirmation.IsDismissed || confirmation.Value != "true") return;
        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");
        if (!await Responses.HandleErrorAsync(response)) await LoadAsync(CurrentPage);
    }
}
