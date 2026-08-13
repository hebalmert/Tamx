using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

public partial class FormWorkOrderDetail
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrderDetail Detail { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrderDetailFormDataDTO? FormData { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private void ServiceChanged(ChangeEventArgs eventArgs)
    {
        Detail.ServiceClientId = Guid.TryParse(
            eventArgs.Value?.ToString(),
            out Guid id)
            ? id
            : Guid.Empty;
    }

    private void TechnicianChanged(ChangeEventArgs eventArgs)
    {
        Detail.TechnicianId = ParseOptionalGuid(eventArgs.Value);
    }

    private static Guid? ParseOptionalGuid(object? value)
    {
        return Guid.TryParse(value?.ToString(), out Guid id)
            && id != Guid.Empty
            ? id
            : null;
    }
}
