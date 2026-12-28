using System.ComponentModel.DataAnnotations;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayment;

public class CxCBillPaymentDTO
{
    public Guid CxCBillId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal PaymentAmount { get; set; }
    public decimal DiscountAmount { get; set; }

    //Diferencia del navegador con UTC, para las fechas del recibo
    public int OffsetMinutes { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }
}
