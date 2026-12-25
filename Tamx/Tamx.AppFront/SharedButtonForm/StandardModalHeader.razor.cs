using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.SharedButtonForm;

public partial class StandardModalHeader
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public string CloseTooltip { get; set; } = "Cerrar";
}
