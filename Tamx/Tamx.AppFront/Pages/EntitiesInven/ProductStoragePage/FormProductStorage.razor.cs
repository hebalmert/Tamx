using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using Tamx.Domain.EntitiesInven;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesInven.ProductStoragePage;

public partial class FormProductStorage
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Parameter, EditorRequired]
    public ProductStorage ProductStorage { get; set; } = null!;

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }
}
