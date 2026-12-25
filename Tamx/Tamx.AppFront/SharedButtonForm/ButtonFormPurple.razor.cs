using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.SharedButtonForm;

public partial class ButtonFormPurple
{
    [Parameter] public string Icon { get; set; } = "fa fa-wand-magic-sparkles";
    [Parameter] public string CssClass { get; set; } = "btn-gradient-purple";
    [Parameter] public EventCallback OnClick { get; set; }
    [Parameter] public string? TooTip { get; set; }
    [Parameter] public string Type { get; set; } = "button";
    [Parameter] public string? Style { get; set; }
    [Parameter] public bool Disabled { get; set; }
}
