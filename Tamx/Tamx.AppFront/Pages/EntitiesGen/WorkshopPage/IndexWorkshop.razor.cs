using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGenDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesGen.WorkshopPage;

public partial class IndexWorkshop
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

    [Inject]
    private WorkshopNotifier Notifier { get; set; } = null!;

    private const string BaseUrl = "api/v1/workshops";
    private const int PageSize = 15;

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;

    public List<WorkshopListDTO>? Workshops { get; set; }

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

        var response = await Repository.GetAsync<List<WorkshopListDTO>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        Workshops = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.Parse(response.HttpResponseMessage.Headers.GetValues("Counting").FirstOrDefault()!);

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null)
    {
        Type component = id == null ? typeof(CreateWorkshop) : typeof(EditWorkshop);
        Dictionary<string, object> parameters = new()
        {
            { "Title", Localizer[id == null ? nameof(Resource.Workshop_New) : nameof(Resource.Workshop_Edit)].Value }
        };
        if (id != null) parameters.Add("Id", id.Value);

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Notifier.NotifyAsync();
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.Workshop)].Value,
                    Localizer[nameof(Resource.Workshop_Saved)].Value,
                    SweetAlertIcon.Success);
            }
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Workshop_Delete)].Value,
            Text = Localizer[nameof(Resource.Workshop_DeleteAsk)].Value,
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Inv_Delete)].Value,
            CancelButtonText = Localizer[nameof(Resource.Inv_Cancel)].Value
        });

        if (confirm.IsDismissed || confirm.Value != "true") return;

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");
        if (await Responses.HandleErrorAsync(response)) return;

        await LoadAsync(CurrentPage);
        await Notifier.NotifyAsync();
    }
}
