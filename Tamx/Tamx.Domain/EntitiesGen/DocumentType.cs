using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPersonas;

namespace Tamx.Domain.EntitiesGen;

public class DocumentType
{
    public Guid DocumentTypeId { get; set; }

    [Required, MaxLength(10)]
    public string DocumentName { get; set; } = null!;

    [MaxLength(100)]
    public string? Description { get; set; }

    public bool Active { get; set; }
    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }
    public ICollection<Client>? Clients { get; set; }
}
