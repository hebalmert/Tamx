namespace Tamx.DomainLogic.EntitiesDentDTO;

public class VehicleVinLookupDTO
{
    public bool WasFound { get; set; }
    public string Vin { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? VehicleType { get; set; }
    public int? Year { get; set; }
    public string? Message { get; set; }
}
