namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class TechBillDTO
{
    public Guid CxPBillId { get; set; }
    public DateTime DateCreated { get; set; }
    public string? PaymentOrderNumber { get; set; }
    public int WorkOrderNumber { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal Balance { get; set; }
    public bool Paid { get; set; }
    public List<TechBillPaymentDTO> CxPBillDetails { get; set; } = new();
}
