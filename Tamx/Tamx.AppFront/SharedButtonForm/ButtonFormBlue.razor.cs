using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.SharedButtonForm;

public partial class ButtonFormBlue
{
    [Parameter] public string Icon { get; set; } = "fa fa-pen-to-square";
    [Parameter] public string CssClass { get; set; } = "btn-gradient-blue";
    [Parameter] public EventCallback OnClick { get; set; }
    [Parameter] public string? TooTip { get; set; }
    [Parameter] public string Type { get; set; } = "button";
    [Parameter] public string? Style { get; set; }

    //Para las acciones que se lanzan una sola vez o que llaman al servidor.
    //Nace en false, asi que los usos que ya existian no cambian.
    [Parameter] public bool Disabled { get; set; }
}
