using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesInven;

public class Purchase
{
    public Guid PurchaseId { get; set; }
    public int PurchaseNumber { get; set; }
    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

    //Nulo solo en las compras anteriores al catalogo de proveedores
    public Guid? SupplierId { get; set; }

    //Copia del nombre del proveedor al momento de comprar
    [MaxLength(150)]
    public string SupplierName { get; set; } = string.Empty;

    [Required]
    public Guid ProductStorageId { get; set; }

    [MaxLength(80)]
    public string? InvoiceNumber { get; set; }

    public PurchaseStatus Status { get; set; } = PurchaseStatus.Draft;
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public ProductStorage? ProductStorage { get; set; }
    public Supplier? Supplier { get; set; }
    public ICollection<PurchaseDetail>? Details { get; set; }

    public decimal Subtotal => Details?.Sum(item => item.Quantity * item.UnitCost) ?? 0;
    public decimal TaxTotal => Details?.Sum(item => item.TaxAmount) ?? 0;
    public decimal Total => Subtotal + TaxTotal;
}
