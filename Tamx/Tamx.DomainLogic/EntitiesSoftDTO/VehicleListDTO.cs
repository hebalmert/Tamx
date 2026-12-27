namespace Tamx.DomainLogic.EntitiesSoftDTO;

//Lo justo que pinta la lista de vehiculos (no viaja el cliente completo)
public class VehicleListDTO
{
    public Guid VehicleId { get; set; }
    public string Plate { get; set; } = null!;
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public int? Year { get; set; }
    public string? VehicleType { get; set; }
    public string? Color { get; set; }
    public string ClientName { get; set; } = null!;
    public int? Mileage { get; set; }
    public bool Active { get; set; }
}
