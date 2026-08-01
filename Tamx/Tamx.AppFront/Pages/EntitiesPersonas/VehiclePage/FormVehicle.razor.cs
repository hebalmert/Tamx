using Microsoft.AspNetCore.Components;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EntitiesDentDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesPersonas.VehiclePage;

public partial class FormVehicle
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Parameter, EditorRequired]
    public Vehicle Vehicle { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsEditControl { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private List<GuidItemModel> Clients { get; set; } = [];
    private List<int>? Years { get; set; }
    private List<VehicleCatalogItemDTO>? Makes { get; set; } = [];
    private List<VehicleCatalogItemDTO>? Models { get; set; } = [];
    private List<VehicleCatalogItemDTO>? VehicleTypes { get; set; } = [];
    private string? SelectedMakeId { get; set; }
    private string? SelectedModelId { get; set; }
    private string? SelectedVehicleTypeId { get; set; }
    private string? VinMessage { get; set; }
    private bool VinWasFound { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var clientResponse = await Repository.GetAsync<List<GuidItemModel>>("api/v1/clients/loadCombo");

        if (clientResponse.Response != null)
        {
            Clients = clientResponse.Response;
        }

        await LoadYearsAsync();

        if (IsEditControl)
        {
            await LoadMakesAsync();
            await LoadEditVehicleCatalogAsync();
        }
    }

    private async Task LoadYearsAsync()
    {
        var response = await Repository.GetAsync<List<int>>("api/v1/vehiclecatalog/years");

        Years = response.Response ?? [];
    }

    private async Task LoadMakesAsync()
    {
        var response = await Repository.GetAsync<List<VehicleCatalogItemDTO>>("api/v1/vehiclecatalog/makes");

        Makes = response.Response ?? [];
    }

    private async Task LoadEditVehicleCatalogAsync()
    {
        if (!IsEditControl || !Vehicle.Year.HasValue || string.IsNullOrWhiteSpace(Vehicle.Brand))
        {
            return;
        }

        SelectedMakeId = Makes?.FirstOrDefault(item => string.Equals(item.Name, Vehicle.Brand, StringComparison.OrdinalIgnoreCase))?.Value;

        if (string.IsNullOrWhiteSpace(SelectedMakeId))
        {
            return;
        }

        await LoadModelsAsync();
        await LoadVehicleTypesAsync();
        SelectedModelId = Models?.FirstOrDefault(item => string.Equals(item.Name, Vehicle.Model, StringComparison.OrdinalIgnoreCase))?.Value;
        SelectedVehicleTypeId = VehicleTypes?.FirstOrDefault(item => string.Equals(item.Name, Vehicle.VehicleType, StringComparison.OrdinalIgnoreCase))?.Value;
    }

    private void ClientChanged(ChangeEventArgs eventArgs)
    {
        if (Guid.TryParse(eventArgs.Value?.ToString(), out Guid clientId))
        {
            Vehicle.ClientId = clientId;
        }
    }

    private async Task YearChanged(ChangeEventArgs eventArgs)
    {
        Vehicle.Year = int.TryParse(eventArgs.Value?.ToString(), out int year) ? year : null;
        Vehicle.Brand = string.Empty;
        Vehicle.Model = string.Empty;
        Vehicle.VehicleType = null;
        SelectedMakeId = null;
        SelectedModelId = null;
        SelectedVehicleTypeId = null;
        Makes = null;
        Models = [];
        VehicleTypes = [];

        if (Vehicle.Year.HasValue)
        {
            await LoadMakesAsync();
            return;
        }

        Makes = [];
    }

    private async Task MakeChanged(ChangeEventArgs eventArgs)
    {
        SelectedMakeId = eventArgs.Value?.ToString();
        Vehicle.Brand = Makes?.FirstOrDefault(item => item.Value == SelectedMakeId)?.Name ?? string.Empty;
        Vehicle.Model = string.Empty;
        Vehicle.VehicleType = null;
        SelectedModelId = null;
        SelectedVehicleTypeId = null;
        Models = null;
        VehicleTypes = null;

        if (string.IsNullOrWhiteSpace(SelectedMakeId))
        {
            Models = [];
            VehicleTypes = [];
            return;
        }

        await LoadModelsAsync();
        await LoadVehicleTypesAsync();
    }

    private void ModelChanged(ChangeEventArgs eventArgs)
    {
        SelectedModelId = eventArgs.Value?.ToString();
        Vehicle.Model = Models?.FirstOrDefault(item => item.Value == SelectedModelId)?.Name ?? string.Empty;
    }

    private void VehicleTypeChanged(ChangeEventArgs eventArgs)
    {
        SelectedVehicleTypeId = eventArgs.Value?.ToString();
        Vehicle.VehicleType = VehicleTypes?.FirstOrDefault(item => item.Value == SelectedVehicleTypeId)?.Name;
    }

    private async Task LoadModelsAsync()
    {
        if (!Vehicle.Year.HasValue || string.IsNullOrWhiteSpace(Vehicle.Brand))
        {
            return;
        }

        string route = $"api/v1/vehiclecatalog/models?year={Vehicle.Year.Value}&make={Uri.EscapeDataString(Vehicle.Brand)}";
        var response = await Repository.GetAsync<List<VehicleCatalogItemDTO>>(route);

        Models = response.Response ?? [];
    }

    private async Task LoadVehicleTypesAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedMakeId))
        {
            return;
        }

        var response = await Repository.GetAsync<List<VehicleCatalogItemDTO>>($"api/v1/vehiclecatalog/types/{SelectedMakeId}");

        VehicleTypes = response.Response ?? [];
    }

    private async Task DecodeVinAsync()
    {
        VinMessage = null;
        VinWasFound = false;
        string vin = Vehicle.Vin?.Trim() ?? string.Empty;

        if (vin.Length != 17)
        {
            VinMessage = "El VIN debe contener 17 caracteres para poder consultarlo.";
            return;
        }

        var response = await Repository.GetAsync<VehicleVinLookupDTO>($"api/v1/vehiclecatalog/decode-vin/{Uri.EscapeDataString(vin)}");

        if (response.Response == null)
        {
            VinMessage = "No fue posible consultar el VIN.";
            return;
        }

        VehicleVinLookupDTO vehicleData = response.Response;
        Vehicle.Vin = vehicleData.Vin;
        VinWasFound = vehicleData.WasFound;
        VinMessage = vehicleData.Message ?? "Información del vehículo cargada desde el VIN.";

        if (!vehicleData.WasFound)
        {
            return;
        }

        Vehicle.Year = vehicleData.Year;
        Vehicle.Brand = vehicleData.Brand ?? string.Empty;
        Vehicle.Model = vehicleData.Model ?? string.Empty;
        Vehicle.VehicleType = vehicleData.VehicleType;
        SelectedMakeId = EnsureCatalogItem(Makes, Vehicle.Brand);

        if (string.IsNullOrWhiteSpace(SelectedMakeId))
        {
            return;
        }

        await LoadModelsAsync();
        await LoadVehicleTypesAsync();
        SelectedModelId = EnsureCatalogItem(Models, Vehicle.Model);
        SelectedVehicleTypeId = EnsureCatalogItem(VehicleTypes, Vehicle.VehicleType);
    }

    private static string? EnsureCatalogItem(List<VehicleCatalogItemDTO>? items, string? name)
    {
        if (items == null || string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        VehicleCatalogItemDTO? existingItem = items.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

        if (existingItem != null)
        {
            return existingItem.Value;
        }

        var catalogItem = new VehicleCatalogItemDTO
        {
            Value = name,
            Name = name
        };

        items.Add(catalogItem);
        return catalogItem.Value;
    }
}
