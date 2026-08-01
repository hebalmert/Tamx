using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesDent;

public class ShadeOption
{
    public Guid ShadeOptionId { get; set; }

    [Required]
    public Guid ShadeScaleId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Code { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    public bool Active { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public ShadeScale? ShadeScale { get; set; }
    public ICollection<WorkOrderDetail>? WorkOrderDetails { get; set; }
}
