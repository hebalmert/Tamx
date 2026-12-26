using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class TabItem
{
    [Parameter, EditorRequired] public string Text { get; set; } = null!;
    [Parameter] public string? Icon { get; set; }
    [Parameter] public bool IsActive { get; set; }
    [Parameter] public EventCallback OnClick { get; set; }
}
