using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class DashboardCard
{
    [Parameter, EditorRequired] public string Href { get; set; } = null!;
    [Parameter, EditorRequired] public string Label { get; set; } = null!;
    [Parameter, EditorRequired] public string Title { get; set; } = null!;
    [Parameter, EditorRequired] public string Description { get; set; } = null!;
    [Parameter, EditorRequired] public string Icon { get; set; } = null!;
    [Parameter] public string? CssClass { get; set; }
}
