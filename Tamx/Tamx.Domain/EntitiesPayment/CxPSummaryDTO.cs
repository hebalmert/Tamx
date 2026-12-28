namespace Tamx.Domain.EntitiesPayment;

public class CxPSummaryDTO
{
    public decimal Pending { get; set; }
    public int OpenAccounts { get; set; }
    public decimal PaidToday { get; set; }
}
