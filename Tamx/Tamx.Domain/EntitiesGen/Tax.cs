using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.Entities;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesGen;

public class Tax
{
    public Guid TaxId { get; set; }
    [Required, MaxLength(50)][Display(Name = nameof(Resource.Tax), ResourceType = typeof(Resource))] public string TaxName { get; set; } = null!;
    [Range(0, 100)][Display(Name = nameof(Resource.Rate), ResourceType = typeof(Resource))] public decimal Rate { get; set; }
    public bool Active { get; set; }
    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public ICollection<ServiceClient>? ServiceClients { get; set; }
}
