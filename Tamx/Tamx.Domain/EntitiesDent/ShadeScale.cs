using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesDent;

public class ShadeScale
{
    public Guid ShadeScaleId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    public bool Active { get; set; }
    public int ShadeOptionsNumber => ShadeOptions?.Count ?? 0;

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public ICollection<ShadeOption>? ShadeOptions { get; set; }
}
