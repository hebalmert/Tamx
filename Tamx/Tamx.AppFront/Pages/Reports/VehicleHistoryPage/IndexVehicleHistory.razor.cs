using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.Reports.VehicleHistoryPage;

public partial class IndexVehicleHistory
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "vehicleId")] public Guid? SelectedVehicle { get; set; }

    private List<GuidItemModel>? Vehicles;
    private Guid VehicleId;
    private List<WorkOrder>? Orders;

    private int CurrentPage = 1;
    private int TotalPages;
    private const int PageSize = 15;

    private const string VehiclesUrl = "api/v1/vehicles/loadCombo";
    private const string HistoryUrl = "api/v1/vehiclehistory";

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>(VehiclesUrl);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        Vehicles = response.Response;

        if (SelectedVehicle is Guid selected)
        {
            VehicleId = selected;
            await LoadAsync();
        }
    }

    private async Task VehicleChanged(ChangeEventArgs eventArgs)
    {
        if (Guid.TryParse(eventArgs.Value?.ToString(), out Guid id) && id != Guid.Empty)
        {
            VehicleId = id;
            await LoadAsync();
        }
        else
        {
            VehicleId = Guid.Empty;
            Orders = null;
        }
    }

    private async Task SelectedPage(int page)
    {
        await LoadAsync(page);
    }

    private async Task LoadAsync(int page = 1)
    {
        if (VehicleId == Guid.Empty)
        {
            return;
        }

        CurrentPage = page;
        var url = $"{HistoryUrl}/{VehicleId}?page={page}&recordsnumber={PageSize}";

        var response = await Repository.GetAsync<List<WorkOrder>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Orders = response.Response;
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        await InvokeAsync(StateHasChanged);
    }
}
