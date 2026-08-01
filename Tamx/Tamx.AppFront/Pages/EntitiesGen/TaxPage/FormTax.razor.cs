using Tamx.Domain.EntitiesGen;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesGen.TaxPage;

public partial class FormTax
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public Tax Tax { get; set; } = null!;

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }
}
