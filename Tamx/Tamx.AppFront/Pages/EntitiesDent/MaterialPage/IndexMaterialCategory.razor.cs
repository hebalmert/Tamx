using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesDent.MaterialPage;

public partial class IndexMaterialCategory
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    private const string CategoriesUrl = "api/v1/productcategories";
    private const string ProductsUrl = "api/v1/products";
    private const int PageSize = 15;
    private const int ProductsPageSize = 100;

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    public List<ProductCategory>? ProductCategories { get; set; }
    public Dictionary<Guid, List<Product>> ProductsByCategoryId { get; } = new();
    public HashSet<Guid> LoadingCategoryIds { get; } = new();
    public Guid? ExpandedCategoryId { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadCategoriesAsync();
        }
    }

    private Task SelectedPage(int page) => LoadCategoriesAsync(page);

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

        var response = await Repository.GetAsync<List<ProductCategory>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        ProductCategories = response.Response;
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        ExpandedCategoryId = null;
        ProductsByCategoryId.Clear();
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

        if (!ProductsByCategoryId.ContainsKey(categoryId))
        {
            await LoadProductsAsync(categoryId);
            return;
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadProductsAsync(Guid categoryId)
    {
        LoadingCategoryIds.Add(categoryId);
        await InvokeAsync(StateHasChanged);

        var response = await Repository.GetAsync<List<Product>>(
            $"{ProductsUrl}?guidid={categoryId}&page=1&recordsnumber={ProductsPageSize}");

        LoadingCategoryIds.Remove(categoryId);

        if (await Responses.HandleErrorAsync(response))
        {
            await InvokeAsync(StateHasChanged);
            return;
        }

        ProductsByCategoryId[categoryId] = response.Response ?? new List<Product>();
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowCategoryModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component = isEdit ? typeof(EditMaterialCategory) : typeof(CreateMaterialCategory);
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

    private async Task ShowProductModalAsync(Guid categoryId, Guid? productId = null)
    {
        bool isEdit = productId.HasValue;
        Type component = isEdit ? typeof(EditMaterial) : typeof(CreateMaterial);
        Dictionary<string, object> parameters = new()
        {
            { "Title", isEdit ? "Editar producto" : "Nuevo producto" },
            { "Id", isEdit ? productId!.Value : categoryId }
        };

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (!result.Succeeded)
            {
                return;
            }

            await LoadCategoriesAsync(CurrentPage);
            ExpandedCategoryId = categoryId;
            await LoadProductsAsync(categoryId);
        });
    }

    private async Task DeleteCategoryAsync(Guid id)
    {
        if (!await ConfirmDeleteAsync())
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

    private async Task DeleteProductAsync(Guid categoryId, Guid productId)
    {
        if (!await ConfirmDeleteAsync())
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{ProductsUrl}/{productId}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await LoadCategoriesAsync(CurrentPage);
        ExpandedCategoryId = categoryId;
        await LoadProductsAsync(categoryId);
    }

    private async Task<bool> ConfirmDeleteAsync()
    {
        var result = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = "Eliminar",
            Text = "¿Desea eliminar este registro?",
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = "Eliminar",
            CancelButtonText = "Cancelar"
        });

        return !result.IsDismissed && result.Value == "true";
    }
}
