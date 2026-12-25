using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesDent;

// Abono (pago parcial) que el cliente deja sobre una orden de trabajo ABIERTA,
// antes de cerrarla/facturarla. Al cerrar, estos abonos se aplican a la cuenta por cobrar.
public class WorkOrderPayment
{
    public Guid WorkOrderPaymentId { get; set; }
    public Guid WorkOrderId { get; set; }
    public DateTime DateCreated { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public int CorporationId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisteredByName { get; set; }

    public Corporation? Corporation { get; set; }
    public WorkOrder? WorkOrder { get; set; }
}
