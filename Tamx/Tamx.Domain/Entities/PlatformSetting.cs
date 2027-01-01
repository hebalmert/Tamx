using System.ComponentModel.DataAnnotations;
using Tamx.xLanguage.Resources;

namespace Tamx.Domain.Entities;

//Un solo registro: lo que la plataforma muestra al cobrar
public class PlatformSetting
{
    [Key]
    public int PlatformSettingId { get; set; }

    //Cuantos pesos colombianos vale un dolar, como referencia en la pagina
    [Range(0, 100000, ErrorMessageResourceName = nameof(Resource.Validation_InvalidFormat), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Platform_UsdToCop), ResourceType = typeof(Resource))]
    public decimal UsdToCop { get; set; }

    //WhatsApp de ventas con codigo de pais, solo numeros
    [MaxLength(25, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Platform_SalesPhone), ResourceType = typeof(Resource))]
    public string? SalesPhone { get; set; }

    [MaxLength(256, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Platform_SalesEmail), ResourceType = typeof(Resource))]
    public string? SalesEmail { get; set; }
}
