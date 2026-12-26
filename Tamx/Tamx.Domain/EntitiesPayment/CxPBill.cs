using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayment;

/// <summary>
/// Cuenta por pagar generada para un servicio terminado de una orden de trabajo.
/// </summary>
public class CxPBill
{
    public Guid CxPBillId { get; set; }
    public DateTime DateCreated { get; set; }

    [MaxLength(25)]
    public string? PaymentOrderNumber { get; set; }

    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public Guid WorkOrderDetailId { get; set; }
    public Guid TechnicianId { get; set; }

    [MaxLength(150)]
    public string TechnicianName { get; set; } = null!;

    [MaxLength(150)]
    public string ServiceName { get; set; } = null!;

    public TecPaymentMethod TechnicianPaymentMethod { get; set; }
    public decimal PaymentValue { get; set; }
    public decimal Quantity { get; set; }
    public decimal Total { get; set; }
    public decimal Balance { get; set; }
    public bool Paid { get; set; }
    public DateTime? DatePaid { get; set; }
    public int CorporationId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisteredByName { get; set; }

    public Corporation? Corporation { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public WorkOrderDetail? WorkOrderDetail { get; set; }
    public Technician? Technician { get; set; }
    public ICollection<CxPBillDetail>? CxPBillDetails { get; set; }
}
