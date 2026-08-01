using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.MaterialPage;

public partial class DetailsMaterial
{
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

    [Parameter]
    public Guid Id { get; set; }

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private const int PageSize = 15;
    private const string BaseUrl = "api/v1/products";

    public ProductCategory? ProductCategory { get; set; }
    public List<Product>? Products { get; set; }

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
        var url = $"{BaseUrl}?guidid={Id}&page={page}&recordsnumber={PageSize}" +
                  (string.IsNullOrWhiteSpace(Filter) ? "" : $"&filter={Filter}");
        var response = await Repository.GetAsync<List<Product>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/productcategories");
            return;
        }

        Products = response.Response;
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        await LoadCategoryAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadCategoryAsync()
    {
        var response = await Repository.GetAsync<ProductCategory>($"/api/v1/productcategories/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/productcategories");
            return;
        }

        ProductCategory = response.Response;
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        var parameters = new Dictionary<string, object>
        {
            ["Title"] = isEdit ? "Edit product" : "New product",
            ["Id"] = isEdit ? id! : Id
        };

        await Modal.ShowAsync(
            isEdit ? typeof(EditMaterial) : typeof(CreateMaterial),
            parameters,
            async result =>
            {
                if (result.Succeeded)
                {
                    await LoadAsync(CurrentPage);
                }
            });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = "Delete",
            Text = "Do you want to delete this record?",
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = "Delete",
            CancelButtonText = "Cancel"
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
    }
}
