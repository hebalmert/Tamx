using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using Tamx.Domain.EntitiesGen;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesGen.WorkshopPage;

public partial class FormWorkshop
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Parameter, EditorRequired]
    public Workshop Workshop { get; set; } = null!;

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }
}
