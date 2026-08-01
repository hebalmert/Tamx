using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Tamx.DomainLogic.EntitiesDentDTO;

namespace Tamx.AppBack.LoadCountries;

public class VehicleCatalogApiService : IVehicleCatalogApiService
{
    private const string BaseUrl = "https://vpic.nhtsa.dot.gov/api/vehicles/";
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;

    public VehicleCatalogApiService(HttpClient httpClient, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(BaseUrl);
        _cache = cache;
    }

    public Task<IReadOnlyList<int>> GetYearsAsync()
    {
        IReadOnlyList<int> years = Enumerable.Range(1886, DateTime.UtcNow.Year + 2 - 1886)
            .Reverse()
            .ToList();

        return Task.FromResult(years);
    }

    public async Task<IReadOnlyList<VehicleCatalogItemDTO>> GetMakesAsync()
    {
        return await _cache.GetOrCreateAsync("vehicle-catalog-makes", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7);
            VehicleApiResponse? response = await _httpClient.GetFromJsonAsync<VehicleApiResponse>("GetAllMakes?format=json");

            return response?.Results
                .Where(item => item.MakeId.HasValue && !string.IsNullOrWhiteSpace(item.MakeName))
                .OrderBy(item => item.MakeName)
                .Select(item => new VehicleCatalogItemDTO
                {
                    Value = item.MakeId!.Value.ToString(),
                    Name = item.MakeName!
                })
                .ToList()
                ?? [];
        }) ?? [];
    }

    public async Task<IReadOnlyList<VehicleCatalogItemDTO>> GetModelsAsync(int year, string make)
    {
        string normalizedMake = Uri.EscapeDataString(make.Trim());
        string cacheKey = $"vehicle-catalog-models-{year}-{normalizedMake}";

        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
            VehicleApiResponse? response = await _httpClient.GetFromJsonAsync<VehicleApiResponse>(
                $"GetModelsForMakeYear/make/{normalizedMake}/modelyear/{year}?format=json");

            return response?.Results
                .Where(item => item.ModelId.HasValue && !string.IsNullOrWhiteSpace(item.ModelName))
                .OrderBy(item => item.ModelName)
                .Select(item => new VehicleCatalogItemDTO
                {
                    Value = item.ModelId!.Value.ToString(),
                    Name = item.ModelName!
                })
                .ToList()
                ?? [];
        }) ?? [];
    }

    public async Task<IReadOnlyList<VehicleCatalogItemDTO>> GetVehicleTypesAsync(string makeId)
    {
        if (!int.TryParse(makeId, out int parsedMakeId))
        {
            return [];
        }

        string cacheKey = $"vehicle-catalog-types-{parsedMakeId}";

        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7);
            VehicleApiResponse? response = await _httpClient.GetFromJsonAsync<VehicleApiResponse>(
                $"GetVehicleTypesForMakeId/{parsedMakeId}?format=json");

            return response?.Results
                .Where(item => !string.IsNullOrWhiteSpace(item.VehicleTypeName))
                .OrderBy(item => item.VehicleTypeName)
                .Select(item => new VehicleCatalogItemDTO
                {
                    Value = item.VehicleTypeId?.ToString() ?? item.VehicleTypeName!,
                    Name = item.VehicleTypeName!
                })
                .ToList()
                ?? [];
        }) ?? [];
    }

    public async Task<VehicleVinLookupDTO> DecodeVinAsync(string vin)
    {
        string normalizedVin = vin.Trim().Replace(" ", string.Empty).ToUpperInvariant();
        VehicleApiResponse? response = await _httpClient.GetFromJsonAsync<VehicleApiResponse>(
            $"DecodeVinValuesExtended/{normalizedVin}?format=json");
        VehicleApiResult? result = response?.Results.FirstOrDefault();

        bool found = result != null && !string.IsNullOrWhiteSpace(result.Make) && !string.IsNullOrWhiteSpace(result.Model);

        return new VehicleVinLookupDTO
        {
            WasFound = found,
            Vin = normalizedVin,
            Brand = result?.Make,
            Model = result?.Model,
            VehicleType = result?.BodyClass ?? result?.VehicleType,
            Year = int.TryParse(result?.ModelYear, out int year) ? year : null,
            Message = found ? null : "No se encontrÃ³ informaciÃ³n para este VIN."
        };
    }

    private sealed class VehicleApiResponse
    {
        public List<VehicleApiResult> Results { get; set; } = [];
    }

    private sealed class VehicleApiResult
    {
        [JsonPropertyName("Make_ID")]
        public int? MakeId { get; set; }

        [JsonPropertyName("Make_Name")]
        public string? MakeName { get; set; }

        [JsonPropertyName("Model_ID")]
        public int? ModelId { get; set; }

        [JsonPropertyName("Model_Name")]
        public string? ModelName { get; set; }

        [JsonPropertyName("VehicleTypeId")]
        public int? VehicleTypeId { get; set; }

        [JsonPropertyName("VehicleTypeName")]
        public string? VehicleTypeName { get; set; }
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? ModelYear { get; set; }
        public string? VehicleType { get; set; }
        public string? BodyClass { get; set; }
    }
}
