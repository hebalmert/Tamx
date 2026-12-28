using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Reports.VehicleHistoryPage;

public partial class IndexVehicleHistory
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "vehicleId")] public Guid? SelectedVehicle { get; set; }

    private const string HistoryUrl = "api/v1/vehiclehistory";
    private const int PageSize = 10;

    private VehicleHistoryDTO? History;
    private Guid VehicleId;
    private int CurrentPage = 1;
    private int TotalPages;

    private string? SelectedText => History == null ? null : $"{History.Plate} - {History.Brand} {History.Model}";

    private string VehicleSummary => string.Join(" · ", new[] { History?.Year?.ToString(), History?.Color }
        .Where(part => !string.IsNullOrWhiteSpace(part)));

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && SelectedVehicle is Guid selected)
        {
            VehicleId = selected;
            await LoadAsync();
        }
    }

    private async Task VehicleSelectedAsync(GuidItemModel item)
    {
        VehicleId = item.Value;
        await LoadAsync();
    }

    private void Clear()
    {
        VehicleId = Guid.Empty;
        History = null;
    }

    private Task SelectedPage(int page) => LoadAsync(page);

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;

        var response = await Repository.GetAsync<VehicleHistoryDTO>($"{HistoryUrl}/{VehicleId}?page={page}&recordsnumber={PageSize}");
        if (await Responses.HandleErrorAsync(response)) return;

        History = response.Response;
        TotalPages = int.Parse(response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private static string VisitInfo(VehicleVisitDTO visit)
    {
        var technicians = visit.Services
            .Select(service => service.TechnicianName?.Trim())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct();

        return string.Join(" · ", new[] { visit.Mileage?.ToString("N0"), string.Join(", ", technicians) }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string StatusCss(WorkOrderStatus status)
    {
        if (status == WorkOrderStatus.Cancelled) return "is-off";
        return status == WorkOrderStatus.Done ? "is-on" : "is-pending";
    }

    private void OpenOrder(Guid id) => Navigation.NavigateTo($"/workorders/details/{id}");

    private void OpenInvoice(Guid id) => Navigation.NavigateTo($"/sells/details/{id}");

    private Task ShowPhotosAsync(VehicleVisitDTO visit)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Visit", visit }
        };

        return Modal.ShowAsync<VisitPhotos>(parameters);
    }
}
