using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.ShadeScalePage;

public partial class DetailsShadeOption
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }

    private const string BaseUrl = "api/v1/shadeoptions";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    public ShadeScale? ShadeScale { get; set; }
    public List<ShadeOption>? ShadeOptions { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            await LoadAsync();
    }

    private Task SelectedPage(int page) => LoadAsync(page);

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        var url = $"{BaseUrl}?guidid={Id}&page={page}&recordsnumber={PageSize}";

        if (!string.IsNullOrWhiteSpace(Filter))
            url += $"&filter={Filter}";

        var response = await Repository.GetAsync<List<ShadeOption>>(url);
        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/shadescales");
            return;
        }

        ShadeOptions = response.Response;
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        await LoadShadeScaleAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadShadeScaleAsync()
    {
        var response = await Repository.GetAsync<ShadeScale>($"/api/v1/shadescales/{Id}");
        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/shadescales");
            return;
        }

        ShadeScale = response.Response;
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        var component = isEdit ? typeof(EditShadeOption) : typeof(CreateShadeOption);
        var parameters = new Dictionary<string, object>
        {
            ["Title"] = isEdit ? "Edit shade option" : "New shade option",
            ["Id"] = isEdit ? id! : Id
        };

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
                await LoadAsync(CurrentPage);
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
            return;

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");
        if (await Responses.HandleErrorAsync(response))
            return;

        await LoadAsync(CurrentPage);
    }
}
