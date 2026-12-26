using Tamx.Domain.Entities;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesSoft;

public class ServiceCategory
{
    public Guid ServiceCategoryId { get; set; }

    [MaxLength(50)]
    [Required]
    [Display(Name = nameof(Resource.Category), ResourceType = typeof(Resource))]
    public string Name { get; set; } = null!;

    [Display(Name = nameof(Resource.Active), ResourceType = typeof(Resource))]
    public bool Active { get; set; }

    [Display(Name = nameof(Resource.Service), ResourceType = typeof(Resource))]
    public int ServicesNumber => ServiceClients?.Count ?? 0;

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public ICollection<ServiceClient>? ServiceClients { get; set; }
}
