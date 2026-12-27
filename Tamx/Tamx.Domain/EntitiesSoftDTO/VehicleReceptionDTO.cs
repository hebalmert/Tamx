namespace Tamx.Domain.EntitiesSoftDTO;

//Lo que se muestra del vehiculo al recibirlo en el taller
public class VehicleReceptionDTO
{
    public Guid VehicleId { get; set; }
    public string Plate { get; set; } = null!;
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public int? Year { get; set; }
    public string? Color { get; set; }
    public string? Vin { get; set; }
    public int? Mileage { get; set; }
    public string ClientName { get; set; } = null!;
    public string? ClientPhone { get; set; }
    public int? LastOrderNumber { get; set; }
    public DateTime? LastOrderDate { get; set; }
    public int? LastOrderMileage { get; set; }
    public int? OpenOrderNumber { get; set; }
}
