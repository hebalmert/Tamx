using System.ComponentModel.DataAnnotations;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayment;

public class CxPBillPaymentDTO
{
    public Guid CxPBillId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal PaymentAmount { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }
}
