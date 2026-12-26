using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class FormWorkOrder
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrder WorkOrder { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrderFormDataDTO? FormData { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsEditControl { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private void PriorityChanged(ChangeEventArgs eventArgs)
    {
        if (int.TryParse(eventArgs.Value?.ToString(), out int value)
            && Enum.IsDefined(typeof(WorkOrderPriority), value))
        {
            WorkOrder.Priority = (WorkOrderPriority)value;
        }
    }

    private string GetDateCreatedDisplay()
    {
        return WorkOrder.DateCreated is null
            ? Localizer[nameof(Resource.WorkOrder_AssignedByBackend)]
            : WorkOrder.DateCreated.Value.ToLocalTime().ToString("MM/dd/yyyy HH:mm");
    }

}
