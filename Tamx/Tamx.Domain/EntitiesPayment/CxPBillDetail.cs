using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayment;

/// <summary>
/// Abono o pago aplicado a una cuenta por pagar de técnico.
/// </summary>
public class CxPBillDetail
{
    public Guid CxPBillDetailId { get; set; }
    public Guid CxPBillId { get; set; }
    public DateTime DateCreated { get; set; }
    public PaymentMethod PaymentMethod { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }

    public decimal PreviousBalance { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal RemainingBalance { get; set; }
    public int CorporationId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisteredByName { get; set; }

    public Corporation? Corporation { get; set; }
    public CxPBill? CxPBill { get; set; }
}
