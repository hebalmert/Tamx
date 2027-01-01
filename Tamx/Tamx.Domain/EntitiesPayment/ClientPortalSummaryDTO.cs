namespace Tamx.Domain.EntitiesPayment;

public class ClientPortalSummaryDTO
{
    public decimal TotalBilled { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal PendingBalance { get; set; }
    public int PendingBills { get; set; }
    public int WorkOrdersCount { get; set; }
    public int InWorkshopCount { get; set; }
    public int FinishedCount { get; set; }
}
