using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesInven;

public class ProductStorage
{
    public Guid ProductStorageId { get; set; }

    [Required, MaxLength(80)]
    public string StorageName { get; set; } = null!;

    public bool Active { get; set; }
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public ICollection<ProductStock>? ProductStocks { get; set; }
}
