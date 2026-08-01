namespace Tamx.Domain.EntitiesPayment;

public class TechnicianPaymentSummaryDTO
{
    public decimal TotalGenerated { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal PendingBalance { get; set; }
    public int PendingCount { get; set; }
    public int PaidCount { get; set; }
}
