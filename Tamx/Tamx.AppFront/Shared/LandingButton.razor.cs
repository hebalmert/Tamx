using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class LandingButton
{
    [Parameter, EditorRequired] public string Text { get; set; } = null!;
    [Parameter] public string? Icon { get; set; }
    [Parameter] public string CssClass { get; set; } = "lp-btn--primary";
    [Parameter] public string Type { get; set; } = "button";
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public EventCallback OnClick { get; set; }
}
