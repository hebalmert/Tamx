using Microsoft.AspNetCore.Components;
using Tamx.Domain.EntitiesGen;

namespace Tamx.AppFront.Pages.EntitiesGen.DocumentTypePage;

public partial class FormDocumentType
{
    [Parameter, EditorRequired]
    public DocumentType DocumentType { get; set; } = null!;

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }
}
