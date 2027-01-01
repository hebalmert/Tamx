using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class TechBillPaymentDTO
{
    public Guid CxPBillDetailId { get; set; }
    public DateTime DateCreated { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? Reference { get; set; }
    public string? Comment { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal RemainingBalance { get; set; }
}
