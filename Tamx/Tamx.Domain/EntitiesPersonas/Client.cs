using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.EnumTypes;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesPersonas;

public class Client
{
    public Guid ClientId { get; set; }

    public DateTime DateCreated { get; set; }

    [MaxLength(120)]
    public string? BusinessName { get; set; }

    [Required, MaxLength(50)]
    [Display(Name = nameof(Resource.FirstName), ResourceType = typeof(Resource))]
    public string FirstName { get; set; } = null!;

    [Required, MaxLength(50)]
    [Display(Name = nameof(Resource.LastName), ResourceType = typeof(Resource))]
    public string LastName { get; set; } = null!;

    [Required, MaxLength(25)]
    [Display(Name = nameof(Resource.Document), ResourceType = typeof(Resource))]
    public string Document { get; set; } = null!;

    public Guid? DocumentTypeId { get; set; }
    public DocumentType? DocumentType { get; set; }


    //Telefono en tres partes (pais, operador y numero) para poder notificar por WhatsApp
    [MaxLength(6, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.PhoneCode), ResourceType = typeof(Resource))]
    public string? CodeCountry { get; set; }

    [MaxLength(6, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.PhoneArea), ResourceType = typeof(Resource))]
    public string? CodeNumber { get; set; }

    public string FullPhone => string.Join(" ", new[] { CodeCountry, CodeNumber, PhoneNumber }.Where(part => !string.IsNullOrWhiteSpace(part)));

    [Required, MaxLength(25)]
    [Display(Name = nameof(Resource.Phone), ResourceType = typeof(Resource))]
    public string PhoneNumber { get; set; } = null!;

    [Required, MaxLength(256)]
    [Display(Name = nameof(Resource.Address), ResourceType = typeof(Resource))]
    public string Address { get; set; } = null!;

    [Required, MaxLength(256), EmailAddress]
    [Display(Name = nameof(Resource.Email), ResourceType = typeof(Resource))]
    public string Email { get; set; } = null!;

    [Required, MaxLength(24), StringLength(24, MinimumLength = 6)]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$")]
    [Display(Name = nameof(Resource.UserName), ResourceType = typeof(Resource))]
    public string UserName { get; set; } = null!;

    public UserType UserType { get; set; } = UserType.Client;
    public string? Imagen { get; set; }
    public bool CreateAccount { get; set; }
    public bool Active { get; set; }
    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    [NotMapped] public string? ImageFullPath { get; set; }
    [NotMapped] public string? ImgBase64 { get; set; }

    //Vive en Identity y se consulta al armar la lista, para mostrar el boton de apagarla
    [NotMapped] public bool TwoFactorEnabled { get; set; }
}
