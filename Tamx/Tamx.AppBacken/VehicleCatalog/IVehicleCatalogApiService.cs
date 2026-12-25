using Tamx.DomainLogic.EntitiesDentDTO;

namespace Tamx.AppBack.VehicleCatalog;

public interface IVehicleCatalogApiService
{
    Task<IReadOnlyList<int>> GetYearsAsync();
    Task<IReadOnlyList<VehicleCatalogItemDTO>> GetMakesAsync();
    Task<IReadOnlyList<VehicleCatalogItemDTO>> GetModelsAsync(int year, string make);
    Task<IReadOnlyList<VehicleCatalogItemDTO>> GetVehicleTypesAsync(string makeId);
    Task<VehicleVinLookupDTO> DecodeVinAsync(string vin);
}
