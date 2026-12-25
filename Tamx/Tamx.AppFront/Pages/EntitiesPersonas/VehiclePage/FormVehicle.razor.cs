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

    private List<int>? Years { get; set; }
    private List<VehicleCatalogItemDTO>? Makes { get; set; } = [];
    private List<VehicleCatalogItemDTO>? Models { get; set; } = [];

    // Autocomplete de marca: filtra en memoria el catalogo ya cacheado y
    // solo renderiza las coincidencias (evita desplegar las miles de marcas de NHTSA).
    private string MakeSearch { get; set; } = string.Empty;
    private List<VehicleCatalogItemDTO>? MakeResults { get; set; }
    private List<VehicleCatalogItemDTO>? VehicleTypes { get; set; } = [];
    private string? SelectedMakeId { get; set; }
    private string? SelectedModelId { get; set; }
    private string? SelectedVehicleTypeId { get; set; }
    private string? VinMessage { get; set; }
    private bool VinWasFound { get; set; }

    protected override async Task OnInitializedAsync()
    {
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

        // Muestra la marca guardada en el buscador al abrir en modo edicion.
        MakeSearch = Vehicle.Brand;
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

    // Nombre del cliente para precargar el buscador al editar (el vehiculo ya trae su Client).
    private string? EditClientName => Vehicle?.Client == null
        ? null
        : (string.IsNullOrWhiteSpace(Vehicle.Client.BusinessName)
            ? $"{Vehicle.Client.FirstName} {Vehicle.Client.LastName}".Trim()
            : Vehicle.Client.BusinessName);

    private void ClientSelected(GuidItemModel client)
    {
        Vehicle.ClientId = client.Value;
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
        MakeSearch = string.Empty;
        MakeResults = null;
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

    // Filtra el catalogo en memoria mientras el usuario escribe (top 20 coincidencias).
    private void OnMakeSearchChanged()
    {
        string term = MakeSearch.Trim();

        // Si el texto ya no coincide con la marca elegida, se limpia la seleccion.
        if (!string.Equals(term, Vehicle.Brand, StringComparison.OrdinalIgnoreCase))
        {
            SelectedMakeId = null;
        }

        if (term.Length < 2)
        {
            MakeResults = null;
            return;
        }

        MakeResults = Makes?
            .Where(item => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Take(20)
            .ToList();
    }

    private async Task SelectMakeAsync(VehicleCatalogItemDTO make)
    {
        MakeSearch = make.Name;
        MakeResults = null;
        SelectedMakeId = make.Value;
        Vehicle.Brand = make.Name;
        Vehicle.Model = string.Empty;
        Vehicle.VehicleType = null;
        SelectedModelId = null;
        SelectedVehicleTypeId = null;
        Models = null;
        VehicleTypes = null;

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
