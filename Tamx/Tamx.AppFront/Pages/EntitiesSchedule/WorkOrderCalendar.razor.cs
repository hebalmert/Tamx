using Tamx.xLanguage.Resources;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.DomainLogic.EnumTypes;
using Tamx.AppFront.GenericModel;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class WorkOrderCalendar
{
    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    private Task ShowWorkOrderSummaryAsync(Guid workOrderId)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", workOrderId },
            { "Title", Localizer[nameof(Resource.WorkOrder_DetailsTitle)].Value }
        };

        return Modal.ShowAsync<WorkOrderCalendarSummary>(parameters);
    }
}
