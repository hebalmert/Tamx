using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class SystemStateScreen
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;

    [Parameter, EditorRequired] public string Message { get; set; } = string.Empty;

    [Parameter, EditorRequired] public string HomeText { get; set; } = string.Empty;

    [Parameter] public string Icon { get; set; } = "fa-circle-info";
}
