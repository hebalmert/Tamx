using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPersonas;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.VehiclePage;

public partial class IndexVehicle
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    private const string BaseUrl = "api/v1/vehicles";
    private const int PageSize = 15;

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    public List<Vehicle>? Vehicles { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private async Task SelectedPage(int page)
    {
        CurrentPage = page;
        await LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        var url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}";

        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Filter}";
        }

        var response = await Repository.GetAsync<List<Vehicle>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        Vehicles = response.Response;
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component;
        Dictionary<string, object> parameters;

        if (isEdit)
        {
            component = typeof(EditVehicle);
            parameters = new Dictionary<string, object>
            {
                { "Id", id! },
                { "Title", "Editar vehiculo" }
            };
        }
        else
        {
            component = typeof(CreateVehicle);
            parameters = new Dictionary<string, object>
            {
                { "Title", "Crear vehiculo" }
            };
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (!result.Succeeded)
            {
                return;
            }

            await LoadAsync(CurrentPage);
            await Alerts.FireAsync(
                Localizer[isEdit ? nameof(Resource.msg_UpdateSuccessTitle) : nameof(Resource.msg_CreateSuccessTitle)],
                Localizer[isEdit ? nameof(Resource.msg_UpdateSuccessMessage) : nameof(Resource.msg_CreateSuccessMessage)],
                SweetAlertIcon.Success);
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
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
        await Alerts.FireAsync(
            Localizer[nameof(Resource.msg_DeleteConfirmationTitle)],
            Localizer[nameof(Resource.msg_DeleteConfirmationText)],
            SweetAlertIcon.Success);
    }

    private static string GetClientName(Vehicle vehicle)
    {
        if (vehicle.Client == null)
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(vehicle.Client.BusinessName)
            ? $"{vehicle.Client.FirstName} {vehicle.Client.LastName}".Trim()
            : vehicle.Client.BusinessName;
    }
}
