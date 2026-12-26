using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.ProductPage;

//Categorias a la izquierda y lo que contiene la seleccionada a la derecha.
public partial class IndexProductCategory
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    private const string CategoriesUrl = "api/v1/productcategories";
    private const string ItemsUrl = "api/v1/products";
    private const int PageSize = 15;
    //Las categorias se traen todas: la lista tiene su propio desplazamiento y buscador
    private const int CategoriesSize = 1000;

    private List<ProductCategory>? Categories;
    private List<Product>? Items;
    private Guid? SelectedCategoryId;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;

    //Si se cambia de categoria rapido, solo vale la ultima respuesta
    private int requestNumber;

    //Cambiar la llave vacia el autocompletar
    private int categoryBoxVersion;
    private int productBoxVersion;
    private bool isShowingOneProduct;

    //Para llevar a la vista la categoria elegida con el autocompletar
    private readonly Dictionary<Guid, ElementReference> categoryElements = new();
    private bool focusCategory;

    private ProductCategory? SelectedCategory => Categories?.FirstOrDefault(category => category.ProductCategoryId == SelectedCategoryId);

    private string? CategoryName(Guid id) => Categories?.FirstOrDefault(category => category.ProductCategoryId == id)?.Name;

    //Lo que muestra la franja: categorias y productos por separado
    private string? Summary => Categories is null
        ? null
        : $"{Localizer["Split_Categories"]}: {Categories.Count}  ·  {Localizer["Split_Products"]}: {Categories.Sum(category => category.ProductsNumber)}";

    protected override async Task OnInitializedAsync()
    {
        if (!await LoadCategoriesAsync())
        {
            return;
        }

        SelectedCategoryId = Categories!.FirstOrDefault()?.ProductCategoryId;
        await LoadItemsAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (focusCategory && SelectedCategoryId is not null && categoryElements.TryGetValue(SelectedCategoryId.Value, out var element))
        {
            focusCategory = false;
            await element.FocusAsync();
        }
    }

    private async Task<bool> LoadCategoriesAsync()
    {
        var response = await Repository.GetAsync<List<ProductCategory>>($"{CategoriesUrl}?page=1&recordsnumber={CategoriesSize}");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return false;
        }

        Categories = response.Response ?? new List<ProductCategory>();
        return true;
    }

    private async Task LoadItemsAsync(int page = 1)
    {
        int request = ++requestNumber;
        isShowingOneProduct = false;
        CurrentPage = page;

        string url = $"{ItemsUrl}?page={page}&recordsnumber={PageSize}";

        if (SelectedCategoryId is not null)
        {
            url += $"&guidid={SelectedCategoryId}";
        }

        var response = await Repository.GetAsync<List<Product>>(url);

        if (request != requestNumber)
        {
            return;
        }

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Items = response.Response ?? new List<Product>();
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.Parse(response.HttpResponseMessage.Headers.GetValues("Counting").FirstOrDefault()!);
        StateHasChanged();
    }

    //Clic en la lista de la izquierda
    private async Task SelectCategoryAsync(Guid? categoryId)
    {
        if (SelectedCategoryId == categoryId && !isShowingOneProduct)
        {
            return;
        }

        categoryBoxVersion++;
        productBoxVersion++;
        SelectedCategoryId = categoryId;
        Items = null;
        await LoadItemsAsync();
    }

    private Task SelectedPage(int page) => LoadItemsAsync(page);

    private async Task CategoryFoundAsync(GuidItemModel found)
    {
        productBoxVersion++;
        SelectedCategoryId = found.Value;
        focusCategory = true;
        Items = null;
        await LoadItemsAsync();
    }

    //Selecciona su categoria y deja en la tabla solo ese producto
    private async Task ProductFoundAsync(GuidItemModel found)
    {
        int request = ++requestNumber;
        var response = await Repository.GetAsync<Product>($"{ItemsUrl}/{found.Value}");

        if (request != requestNumber)
        {
            return;
        }

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Product product = response.Response!;
        categoryBoxVersion++;
        SelectedCategoryId = product.ProductCategoryId;
        focusCategory = true;
        Items = new List<Product> { product };
        isShowingOneProduct = true;
        TotalPages = 1;
        TotalRecords = 1;
    }

    private Task ProductClearedAsync()
    {
        return isShowingOneProduct ? LoadItemsAsync() : Task.CompletedTask;
    }

    private async Task ReloadAsync(int page = 1)
    {
        if (!await LoadCategoriesAsync())
        {
            return;
        }

        productBoxVersion++;
        await LoadItemsAsync(page);
        StateHasChanged();
    }

    private async Task ShowCategoryModalAsync(Guid? id = null)
    {
        bool isEdit = id.HasValue;
        Type component = isEdit ? typeof(EditProductCategory) : typeof(CreateProductCategory);
        Dictionary<string, object> parameters = new()
        {
            { "Title", Localizer[isEdit ? "Split_EditCategory" : "Split_NewCategory"].Value }
        };

        if (isEdit)
        {
            parameters.Add("Id", id!.Value);
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await ReloadAsync(CurrentPage);
            }
        });
    }

    //Crear usa la categoria seleccionada; editar usa el id del registro
    private async Task ShowItemModalAsync(Guid? itemId = null)
    {
        bool isEdit = itemId.HasValue;
        Type component = isEdit ? typeof(EditProduct) : typeof(CreateProduct);
        Dictionary<string, object> parameters = new()
        {
            { "Title", Localizer[isEdit ? "Split_EditProduct" : "Split_NewProduct"].Value },
            { "Id", isEdit ? itemId!.Value : SelectedCategoryId!.Value }
        };

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await ReloadAsync(CurrentPage);
            }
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

        SelectedCategoryId = null;
        await ReloadAsync();
    }

    private async Task DeleteItemAsync(Guid id)
    {
        if (!await ConfirmDeleteAsync())
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{ItemsUrl}/{id}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await ReloadAsync();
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
