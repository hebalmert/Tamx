using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.xLanguage.Resources;

namespace Tamx.Domain.EntitiesInven;

public class Supplier
{
    public Guid SupplierId { get; set; }

    [Required(ErrorMessageResourceName = nameof(Resource.Validation_Required), ErrorMessageResourceType = typeof(Resource))]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    public Guid? DocumentTypeId { get; set; }

    [MaxLength(25)]
    public string? Document { get; set; }

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(256)]
    [EmailAddress]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? ContactName { get; set; }

    public bool Active { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public DocumentType? DocumentType { get; set; }
}
