using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class StandardIndexHeader
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string? Description { get; set; }

    [Parameter]
    public string Icon { get; set; } = "fa fa-table";

    [Parameter]
    public RenderFragment? Tools { get; set; }
}
