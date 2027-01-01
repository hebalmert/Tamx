namespace Tamx.DomainLogic.EntitiesSaaSDTO;

public class PublicPlanDTO
{
    public int SoftPlanId { get; set; }
    public string Name { get; set; } = null!;
    public decimal Price { get; set; }
    public int Months { get; set; }
    public int WorkshopLimit { get; set; }
    public int VehicleLimit { get; set; }
}
