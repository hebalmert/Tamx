namespace Tamx.DomainLogic.EntitiesSaaSDTO;

public class SignupResultDTO
{
    public string CorporationName { get; set; } = null!;
    public string PlanName { get; set; } = null!;
    public DateTime ValidUntil { get; set; }
    public string Email { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public bool EmailSent { get; set; }
}
