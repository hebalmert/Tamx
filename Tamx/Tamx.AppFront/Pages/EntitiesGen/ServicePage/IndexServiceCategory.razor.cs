using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesGen.ServicePage;

public partial class IndexServiceCategory
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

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

    private const string CategoriesUrl = "api/v1/servicecategories";
    private const string ServicesUrl = "api/v1/serviceclients";
    private const int PageSize = 15;
    private const int ServicesPageSize = 100;

    private string Filter { get; set; } = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    public List<ServiceCategory>? ServiceCategories { get; set; }
    public Dictionary<Guid, List<ServiceClient>> ServicesByCategoryId { get; } = new();
    public HashSet<Guid> LoadingCategoryIds { get; } = new();
    public Guid? ExpandedCategoryId { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadCategoriesAsync();
        }
    }

    private Task SelectedPage(int page)
    {
        return LoadCategoriesAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadCategoriesAsync();
    }

    private async Task LoadCategoriesAsync(int page = 1)
    {
        CurrentPage = page;

        string url = $"{CategoriesUrl}?page={page}&recordsnumber={PageSize}";
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Uri.EscapeDataString(Filter)}";
        }

        var response = await Repository.GetAsync<List<ServiceCategory>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        ServiceCategories = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        ExpandedCategoryId = null;
        ServicesByCategoryId.Clear();
        LoadingCategoryIds.Clear();

        await InvokeAsync(StateHasChanged);
    }

    private async Task ToggleExpandedCategoryAsync(Guid categoryId)
    {
        if (ExpandedCategoryId == categoryId)
        {
            ExpandedCategoryId = null;
            await InvokeAsync(StateHasChanged);
            return;
        }

        ExpandedCategoryId = categoryId;

        if (!ServicesByCategoryId.ContainsKey(categoryId))
        {
            await LoadServicesAsync(categoryId);
            return;
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadServicesAsync(Guid categoryId)
    {
        LoadingCategoryIds.Add(categoryId);
        await InvokeAsync(StateHasChanged);

        string url = $"{ServicesUrl}?guidid={categoryId}&page=1&recordsnumber={ServicesPageSize}";
        var response = await Repository.GetAsync<List<ServiceClient>>(url);

        LoadingCategoryIds.Remove(categoryId);

        if (await Responses.HandleErrorAsync(response))
        {
            await InvokeAsync(StateHasChanged);
            return;
        }

        ServicesByCategoryId[categoryId] = response.Response ?? new List<ServiceClient>();
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowCategoryModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component = isEdit ? typeof(EditServiceCategory) : typeof(CreateServiceCategory);
        Dictionary<string, object> parameters = new()
        {
            { "Title", isEdit ? "Editar categoría" : "Nueva categoría" }
        };

        if (isEdit)
        {
            parameters.Add("Id", id!);
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadCategoriesAsync(CurrentPage);
            }
        });
    }

    private async Task ShowServiceModalAsync(Guid categoryId, Guid? serviceId = null)
    {
        bool isEdit = serviceId.HasValue;
        Type component = isEdit ? typeof(EditServiceClient) : typeof(CreateServiceClient);
        Dictionary<string, object> parameters = new()
        {
            { "Title", isEdit ? "Editar servicio" : "Nuevo servicio" },
            { "Id", isEdit ? serviceId!.Value : categoryId }
        };

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (!result.Succeeded)
            {
                return;
            }

            await LoadCategoriesAsync(CurrentPage);
            ExpandedCategoryId = categoryId;
            await LoadServicesAsync(categoryId);
        });
    }

    private async Task DeleteCategoryAsync(Guid id)
    {
        var confirm = await ConfirmDeleteAsync();
        if (!confirm)
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{CategoriesUrl}/{id}");
        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await LoadCategoriesAsync(CurrentPage);
    }

    private async Task DeleteServiceAsync(Guid categoryId, Guid serviceId)
    {
        var confirm = await ConfirmDeleteAsync();
        if (!confirm)
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{ServicesUrl}/{serviceId}");
        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await LoadCategoriesAsync(CurrentPage);
        ExpandedCategoryId = categoryId;
        await LoadServicesAsync(categoryId);
    }

    private async Task<bool> ConfirmDeleteAsync()
    {
        var result = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        return !result.IsDismissed && result.Value == "true";
    }
}
