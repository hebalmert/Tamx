using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class StatusStep
{
    [Parameter, EditorRequired] public string Text { get; set; } = null!;
    [Parameter] public string? Icon { get; set; }
    [Parameter] public string? Label { get; set; }
    [Parameter] public string? CssClass { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback OnClick { get; set; }
}
