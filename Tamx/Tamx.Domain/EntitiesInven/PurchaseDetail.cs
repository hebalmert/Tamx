using Tamx.Domain.EntitiesDent;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesInven;

public class PurchaseDetail
{
    public Guid PurchaseDetailId { get; set; }
    public Guid PurchaseId { get; set; }
    public Guid ProductId { get; set; }

    [Range(0.01, 999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; }

    [Range(0, 999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitCost { get; set; }

    [Range(0, 100)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxRate { get; set; }

    public int CorporationId { get; set; }

    public Purchase? Purchase { get; set; }
    public Product? Product { get; set; }

    [NotMapped]
    public decimal TaxAmount => Math.Round(Quantity * UnitCost * TaxRate / 100, 2);
}
