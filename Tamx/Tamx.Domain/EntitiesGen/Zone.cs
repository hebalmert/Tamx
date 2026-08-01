using Tamx.Domain.Entities;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesGen;

public class Zone
{
    public Guid ZoneId { get; set; }

    [Required]
    public int StateId { get; set; }

    [Required]
    public int CityId { get; set; }

    [Required]
    [MaxLength(50)]
    [Display(Name = nameof(Resource.Zone), ResourceType = typeof(Resource))]
    public string ZoneName { get; set; } = null!;

    public bool Active { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public State? State { get; set; }

    public City? City { get; set; }
}
