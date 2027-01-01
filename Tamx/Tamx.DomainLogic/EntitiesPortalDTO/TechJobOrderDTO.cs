namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class TechJobOrderDTO
{
    public int WorkOrderNumber { get; set; }
    public DateTime DueDate { get; set; }
    public string? VehiclePlate { get; set; }
    public TechPersonDTO? Client { get; set; }
    public TechVehicleDTO? Vehicle { get; set; }
}
