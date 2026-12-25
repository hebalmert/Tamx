using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesBilling;

namespace Tamx.Domain.EntitiesPayment;

public class CxCBill
{
    public Guid CxCBillId { get; set; }
    public DateTime DateCreated { get; set; }

    [MaxLength(25)]
    public string? CollectionNumber { get; set; }

    public Guid SellId { get; set; }
    public Guid ClientId { get; set; }

    [MaxLength(150)]
    public string ClientName { get; set; } = null!;

    [MaxLength(250)]
    public string Description { get; set; } = null!;

    public decimal Total { get; set; }
    public decimal Balance { get; set; }
    public bool Paid { get; set; }
    public DateTime? DatePaid { get; set; }
    public bool Cancelled { get; set; }
    public DateTime? DateCancelled { get; set; }

    [MaxLength(500)]
    public string? CancellationReason { get; set; }

    [MaxLength(450)]
    public string? CancelledByUserId { get; set; }

    [MaxLength(150)]
    public string? CancelledByName { get; set; }

    public int CorporationId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisteredByName { get; set; }

    public Corporation? Corporation { get; set; }
    public Sell? Sell { get; set; }
    public ICollection<CxCBillDetail>? CxCBillDetails { get; set; }

    // Vehiculo de la cuenta (se resuelve desde el Sell) para agrupar las cuentas del cliente por vehiculo.
    [NotMapped] public string? VehicleName { get; set; }
}
