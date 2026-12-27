using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class EntryPhotoCard
{
    [Parameter, EditorRequired]
    public string? Url { get; set; }

    [Parameter, EditorRequired]
    public string Caption { get; set; } = null!;

    [Parameter]
    public bool CanRemove { get; set; }

    [Parameter]
    public string? RemoveText { get; set; }

    [Parameter]
    public EventCallback OnRemove { get; set; }
}
