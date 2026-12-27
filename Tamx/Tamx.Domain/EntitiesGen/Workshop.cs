using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.xLanguage.Resources;

namespace Tamx.Domain.EntitiesGen;

//Cada sede del taller. Las bodegas, las personas y las ordenes pertenecen a una
public class Workshop
{
    public Guid WorkshopId { get; set; }

    [Required(ErrorMessageResourceName = nameof(Resource.Validation_Required), ErrorMessageResourceType = typeof(Resource))]
    [MaxLength(80, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Workshop), ResourceType = typeof(Resource))]
    public string Name { get; set; } = null!;

    [MaxLength(200, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Address), ResourceType = typeof(Resource))]
    public string? Address { get; set; }

    //Telefono en tres partes (pais, operador y numero) para poder notificar por WhatsApp
    [MaxLength(6, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    public string? CodeCountry { get; set; }

    [MaxLength(6, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    public string? CodeNumber { get; set; }

    [MaxLength(25, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Phone), ResourceType = typeof(Resource))]
    public string? PhoneNumber { get; set; }

    public bool Active { get; set; }
    public DateTime DateCreated { get; set; }
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
}
