using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;

namespace Tamx.DomainLogic.AppResponses;

//Lo unico que mandan las pantallas de la verificacion en dos pasos: el codigo.
//El usuario NO viaja aqui, sale del token.
public class TwoFactorCodeDTO
{
    [Required(ErrorMessageResourceName = nameof(Resource.Validation_Required), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.TwoFa_Code), ResourceType = typeof(Resource))]
    public string Code { get; set; } = string.Empty;
}
