namespace Tamx.DomainLogic.EntitiesSaaSDTO;

//Todo lo que la pagina publica necesita, en una sola llamada
public class LandingDTO
{
    public List<PublicPlanDTO> Plans { get; set; } = [];
    public decimal UsdToCop { get; set; }
    public string? SalesPhone { get; set; }
    public string? SalesEmail { get; set; }
}
