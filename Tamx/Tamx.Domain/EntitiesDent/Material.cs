using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesDent;

public class Product
{
    public Guid ProductId { get; set; }

    [Required]
    public Guid ProductCategoryId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    [MaxLength(250)]
    public string? Description { get; set; }

    [Range(0, 999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Cost { get; set; }

    [Range(0, 999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public Guid? TaxId { get; set; }

    public bool Active { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public ProductCategory? ProductCategory { get; set; }
    public Tax? Tax { get; set; }
    public ICollection<WorkOrderDetail>? WorkOrderDetails { get; set; }
}
