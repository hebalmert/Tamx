using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPayment;

namespace Tamx.Domain.EntitiesBilling;

public class Sell
{
    public Guid SellId { get; set; }
    public DateTime DateCreated { get; set; }

    [MaxLength(25)]
    public string? InvoiceNumber { get; set; }

    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public Guid ClientId { get; set; }
    public Guid VehicleId { get; set; }

    [MaxLength(150)]
    public string ClientName { get; set; } = null!;

    [MaxLength(150)]
    public string VehicleName { get; set; } = null!;

    [MaxLength(25)]
    public string? ClientDocument { get; set; }

    [MaxLength(256)]
    public string? ClientAddress { get; set; }

    public decimal SubTotal { get; set; }
    public decimal TotalTax { get; set; }
    public decimal Total { get; set; }
    public bool Paid { get; set; }
    public DateTime? DatePaid { get; set; }
    public bool Cancelled { get; set; }
    public DateTime? DateCancelled { get; set; }
    public int CorporationId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisteredByName { get; set; }

    public Corporation? Corporation { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public ICollection<SellDetail>? SellDetails { get; set; }
    public ICollection<CxCBill>? CxCBills { get; set; }
}
