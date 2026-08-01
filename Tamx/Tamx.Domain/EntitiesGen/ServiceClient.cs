using Tamx.Domain.Entities;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesGen;

public class ServiceClient
{
    public Guid ServiceClientId { get; set; }

    [MaxLength(20)]
    [Required]
    [Display(Name = nameof(Resource.Code), ResourceType = typeof(Resource))]
    public string ServiceCode { get; set; } = null!;

    [MaxLength(50)]
    public string? ExternalCode { get; set; }

    [Required]
    [Display(Name = nameof(Resource.Category), ResourceType = typeof(Resource))]
    public Guid ServiceCategoryId { get; set; }

    [MaxLength(50)]
    [Required]
    [Display(Name = nameof(Resource.Service), ResourceType = typeof(Resource))]
    public string ServiceName { get; set; } = null!;

    [MaxLength(250)]
    [Display(Name = nameof(Resource.Description), ResourceType = typeof(Resource))]
    public string? Description { get; set; }

    [Required]
    [Display(Name = nameof(Resource.Cost_Price), ResourceType = typeof(Resource))]
    public decimal Cost { get; set; }

    [Required]
    [Display(Name = nameof(Resource.Tax), ResourceType = typeof(Resource))]
    public Guid TaxId { get; set; }

    [Required]
    [Display(Name = nameof(Resource.Price), ResourceType = typeof(Resource))]
    public decimal Price { get; set; }

    [Display(Name = nameof(Resource.Active), ResourceType = typeof(Resource))]
    public bool Active { get; set; }

    public int TurnaroundDays { get; set; }

    public bool RequiresToothSelection { get; set; }

    public bool RequiresShade { get; set; }

    public bool RequiresProduct { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public ServiceCategory? ServiceCategory { get; set; }

    public Tax? Tax { get; set; }
}
