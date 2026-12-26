using Tamx.Domain.EntitiesSoft;
using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

//Categorias a la izquierda y lo que contiene la seleccionada a la derecha.
public partial class IndexServiceCategory
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    private const string CategoriesUrl = "api/v1/servicecategories";
    private const string ItemsUrl = "api/v1/serviceclients";
    private const int PageSize = 15;
    //Las categorias se traen todas: la lista tiene su propio desplazamiento y buscador
    private const int CategoriesSize = 1000;

    private List<ServiceCategory>? Categories;
    private List<ServiceClient>? Items;
    private Guid? SelectedCategoryId;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;

    //Si se cambia de categoria rapido, solo vale la ultima respuesta
    private int requestNumber;

    //Cambiar la llave vacia el autocompletar
    private int categoryBoxVersion;
    private int serviceBoxVersion;
    private bool isShowingOneService;

    //Para llevar a la vista la categoria elegida con el autocompletar
    private readonly Dictionary<Guid, ElementReference> categoryElements = new();
    private bool focusCategory;

    private ServiceCategory? SelectedCategory => Categories?.FirstOrDefault(category => category.ServiceCategoryId == SelectedCategoryId);

    private string? CategoryName(Guid id) => Categories?.FirstOrDefault(category => category.ServiceCategoryId == id)?.Name;

    //Lo que muestra la franja: categorias y servicios por separado
    private string? Summary => Categories is null
        ? null
        : $"{Localizer["Split_Categories"]}: {Categories.Count}  ·  {Localizer["Split_Services"]}: {Categories.Sum(category => category.ServicesNumber)}";

    protected override async Task OnInitializedAsync()
    {
        if (!await LoadCategoriesAsync())
        {
            return;
        }

        SelectedCategoryId = Categories!.FirstOrDefault()?.ServiceCategoryId;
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
        var response = await Repository.GetAsync<List<ServiceCategory>>($"{CategoriesUrl}?page=1&recordsnumber={CategoriesSize}");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return false;
        }

        Categories = response.Response ?? new List<ServiceCategory>();
        return true;
    }

    private async Task LoadItemsAsync(int page = 1)
    {
        int request = ++requestNumber;
        isShowingOneService = false;
        CurrentPage = page;

        string url = $"{ItemsUrl}?page={page}&recordsnumber={PageSize}";

        if (SelectedCategoryId is not null)
        {
            url += $"&guidid={SelectedCategoryId}";
        }

        var response = await Repository.GetAsync<List<ServiceClient>>(url);

        if (request != requestNumber)
        {
            return;
        }

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Items = response.Response ?? new List<ServiceClient>();
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.Parse(response.HttpResponseMessage.Headers.GetValues("Counting").FirstOrDefault()!);
        StateHasChanged();
    }

    //Clic en la lista de la izquierda
    private async Task SelectCategoryAsync(Guid? categoryId)
    {
        if (SelectedCategoryId == categoryId && !isShowingOneService)
        {
            return;
        }

        categoryBoxVersion++;
        serviceBoxVersion++;
        SelectedCategoryId = categoryId;
        Items = null;
        await LoadItemsAsync();
    }

    private Task SelectedPage(int page) => LoadItemsAsync(page);

    private async Task CategoryFoundAsync(GuidItemModel found)
    {
        serviceBoxVersion++;
        SelectedCategoryId = found.Value;
        focusCategory = true;
        Items = null;
        await LoadItemsAsync();
    }

    //Selecciona su categoria y deja en la tabla solo ese servicio
    private async Task ServiceFoundAsync(GuidItemModel found)
    {
        int request = ++requestNumber;
        var response = await Repository.GetAsync<ServiceClient>($"{ItemsUrl}/{found.Value}");

        if (request != requestNumber)
        {
            return;
        }

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        ServiceClient service = response.Response!;
        categoryBoxVersion++;
        SelectedCategoryId = service.ServiceCategoryId;
        focusCategory = true;
        Items = new List<ServiceClient> { service };
        isShowingOneService = true;
        TotalPages = 1;
        TotalRecords = 1;
    }

    private Task ServiceClearedAsync()
    {
        return isShowingOneService ? LoadItemsAsync() : Task.CompletedTask;
    }

    private async Task ReloadAsync(int page = 1)
    {
        if (!await LoadCategoriesAsync())
        {
            return;
        }

        serviceBoxVersion++;
        await LoadItemsAsync(page);
        StateHasChanged();
    }

    private async Task ShowCategoryModalAsync(Guid? id = null)
    {
        bool isEdit = id.HasValue;
        Type component = isEdit ? typeof(EditServiceCategory) : typeof(CreateServiceCategory);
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
        Type component = isEdit ? typeof(EditServiceClient) : typeof(CreateServiceClient);
        Dictionary<string, object> parameters = new()
        {
            { "Title", Localizer[isEdit ? "Split_EditService" : "Split_NewService"].Value },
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
