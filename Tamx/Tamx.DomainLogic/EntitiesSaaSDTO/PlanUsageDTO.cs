namespace Tamx.DomainLogic.EntitiesSaaSDTO;

//Lo que el taller ve de su plan
public class PlanUsageDTO
{
    public string CorporationName { get; set; } = null!;
    public string PlanName { get; set; } = null!;
    public decimal Price { get; set; }
    public DateTime DateEnd { get; set; }
    public int DaysLeft { get; set; }
    public int Vehicles { get; set; }
    public int VehicleLimit { get; set; }
    public int Workshops { get; set; }
    public int WorkshopLimit { get; set; }
    public string? SalesPhone { get; set; }
    public string? SalesEmail { get; set; }
}
