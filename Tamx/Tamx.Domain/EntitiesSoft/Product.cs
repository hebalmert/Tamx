using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesSoft;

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

    // Tres niveles de precio (precio1 = Price). Se elige cual aplicar al cargar el repuesto.
    [Range(0, 999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price2 { get; set; }

    [Range(0, 999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price3 { get; set; }

    // Porcentaje de ganancia de cada precio: al cambiar el costo en una compra se recalcula con el
    [Column(TypeName = "decimal(18,4)")]
    public decimal? Gain1 { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal? Gain2 { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal? Gain3 { get; set; }

    public Guid? TaxId { get; set; }

    [MaxLength(150)]
    public string? Imagen1 { get; set; }

    [MaxLength(150)]
    public string? Imagen2 { get; set; }

    public bool Active { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public ProductCategory? ProductCategory { get; set; }
    public Tax? Tax { get; set; }
    public ICollection<WorkOrderDetail>? WorkOrderDetails { get; set; }

    [NotMapped] public string? ImageFullPath1 { get; set; }

    [NotMapped] public string? ImageFullPath2 { get; set; }

    [NotMapped] public string? ImgBase64_1 { get; set; }

    [NotMapped] public string? ImgBase64_2 { get; set; }
}
