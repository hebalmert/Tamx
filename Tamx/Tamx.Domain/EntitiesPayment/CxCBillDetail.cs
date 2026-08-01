using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayment;

public class CxCBillDetail
{
    public Guid CxCBillDetailId { get; set; }

    [MaxLength(25)]
    public string? PaymentNumber { get; set; }

    public Guid CxCBillId { get; set; }
    public DateTime DateCreated { get; set; }
    public PaymentMethod PaymentMethod { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }

    public decimal PreviousBalance { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal RemainingBalance { get; set; }
    public int CorporationId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisteredByName { get; set; }

    public Corporation? Corporation { get; set; }
    public CxCBill? CxCBill { get; set; }
}
