using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class QuantityStepper
{
    [Parameter, EditorRequired] public decimal Value { get; set; }
    [Parameter] public decimal Min { get; set; } = 1;
    [Parameter] public EventCallback<int> OnChange { get; set; }
    [Parameter] public string? LessTooltip { get; set; }
    [Parameter] public string? MoreTooltip { get; set; }
}
