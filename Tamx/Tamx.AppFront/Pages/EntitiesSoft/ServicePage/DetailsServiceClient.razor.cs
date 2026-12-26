using Tamx.Domain.EntitiesSoft;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

public partial class DetailsServiceClient
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }

    private string Filter { get; set; } = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private const int PageSize = 15;
    private const string BaseUrl = "api/v1/serviceclients";

    public ServiceCategory? ServiceCategory { get; set; }
    public List<ServiceClient>? ServiceClients { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            await LoadAsync();
    }

    private Task SelectedPage(int page)
        => LoadAsync(page);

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

        var responseHttp = await _repository.GetAsync<List<ServiceClient>>(url);

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo("/servicecategories");
            return;
        }

        ServiceClients = responseHttp.Response;
        TotalPages = int.Parse(responseHttp.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        await LoadCategoryAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadCategoryAsync()
    {
        var responseHttp = await _repository.GetAsync<ServiceCategory>($"/api/v1/servicecategories/{Id}");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo("/servicecategories");
            return;
        }

        ServiceCategory = responseHttp.Response;
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        var component = isEdit ? typeof(EditServiceClient) : typeof(CreateServiceClient);
        var parameters = new Dictionary<string, object>
        {
            {
                "Title",
                Localizer[isEdit ? nameof(Resource.Edit_Service) : nameof(Resource.Create_Service)].Value
            }
        };

        if (isEdit)
            parameters["Id"] = id!;
        else
            parameters["Id"] = Id;

        await _modalService.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
                await LoadAsync(CurrentPage);
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var result = await _sweetAlert.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (result.IsDismissed || result.Value != "true")
            return;

        var responseHttp = await _repository.DeleteAsync($"{BaseUrl}/{id}");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
            return;

        await LoadAsync(CurrentPage);
    }
}
