using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesGen.ServicePage;

public partial class IndexServiceCategory
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    private string Filter { get; set; } = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private const int PageSize = 15;
    private const string BaseUrl = "api/v1/servicecategories";

    public List<ServiceCategory>? ServiceCategories { get; set; }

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
        var url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}";

        if (!string.IsNullOrWhiteSpace(Filter))
            url += $"&filter={Filter}";

        var responseHttp = await _repository.GetAsync<List<ServiceCategory>>(url);

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo("/");
            return;
        }

        ServiceCategories = responseHttp.Response;
        TotalPages = int.Parse(responseHttp.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        var component = isEdit ? typeof(EditServiceCategory) : typeof(CreateServiceCategory);
        var parameters = new Dictionary<string, object>
        {
            {
                "Title",
                Localizer[isEdit ? nameof(Resource.Edit_Service) : nameof(Resource.Create_Service)].Value
            }
        };

        if (isEdit)
            parameters["Id"] = id!;

        await _modalService.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
                await LoadAsync(CurrentPage);
        });
    }

    private void ShowModalDetailsAsync(Guid id)
    {
        _navigationManager.NavigateTo($"/serviceclients/details/{id}");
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
