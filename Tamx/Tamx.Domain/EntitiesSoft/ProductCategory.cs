using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesSoft;

public class ProductCategory
{
    public Guid ProductCategoryId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    public bool Active { get; set; }
    public int ProductsNumber => Products?.Count ?? 0;

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public ICollection<Product>? Products { get; set; }
}
