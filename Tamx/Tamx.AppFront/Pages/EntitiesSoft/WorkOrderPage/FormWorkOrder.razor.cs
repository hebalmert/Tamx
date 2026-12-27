using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class FormWorkOrder
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrder WorkOrder { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsEditControl { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter, EditorRequired]
    public List<WorkOrderEntryPhotoDTO> Photos { get; set; } = null!;

    private bool ShowPhotos;
    private bool IsReceived => IsEditControl && WorkOrder.Status != WorkOrderStatus.Draft;

    private static readonly string[] FuelMarks = ["E", "1/4", "1/2", "3/4", "F"];
    private VehicleReceptionDTO? Reception;
    private string? VehicleText;

    protected override async Task OnInitializedAsync()
    {
        if (IsEditControl)
        {
            await LoadReceptionAsync();
        }
    }

    private async Task VehicleSelectedAsync(GuidItemModel item)
    {
        WorkOrder.VehicleId = item.Value;
        VehicleText = item.Name;
        await LoadReceptionAsync();
    }

    private void VehicleCleared()
    {
        WorkOrder.VehicleId = Guid.Empty;
        VehicleText = null;
        Reception = null;
    }

    private async Task LoadReceptionAsync()
    {
        string url = $"api/v1/workorders/reception/{WorkOrder.VehicleId}"
            + (IsEditControl ? $"?orderId={WorkOrder.WorkOrderId}" : string.Empty);
        var response = await Repository.GetAsync<VehicleReceptionDTO>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Reception = response.Response;

        if (Reception != null)
        {
            VehicleText = $"{Reception.Plate} - {Reception.Brand} {Reception.Model} - {Reception.ClientName}";
        }
    }

    //En una orden ya creada se muestra la placa con la que entro el vehiculo
    private string? ShownPlate => Reception == null
        ? null
        : IsEditControl && WorkOrder.Vehicle?.VehicleId == Reception.VehicleId
            ? WorkOrder.VehiclePlate ?? Reception.Plate
            : Reception.Plate;

    private string Summary => string.Join(" · ", new[] { Reception?.Year?.ToString(), Reception?.Color, Reception?.Vin }
        .Where(part => !string.IsNullOrWhiteSpace(part)));

    private string LastVisit => Reception?.LastOrderNumber == null
        ? Localizer[nameof(Resource.WorkOrder_FirstVisit)]
        : string.Join(" · ", new[]
            {
                $"#{Reception.LastOrderNumber}",
                Reception.LastOrderDate?.ToLocalTime().ToString("MM/dd/yyyy"),
                Reception.LastOrderMileage == null ? null : $"{Reception.LastOrderMileage:N0} km"
            }
            .Where(part => part != null));

    private string OrderCaption => WorkOrder.DateCreated == null
        ? Localizer[nameof(Resource.WorkOrder_AssignedByBackend)]
        : $"#{WorkOrder.WorkOrderNumber} · {WorkOrder.DateCreated.Value.ToLocalTime():MM/dd/yyyy HH:mm}";
}
