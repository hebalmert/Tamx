using Tamx.AppFront.GenericModel;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class TechnicianCalendar
{
    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private Task ShowTechnicianTaskSummaryAsync(Guid workOrderDetailId)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", workOrderDetailId },
            { "Title", Localizer[nameof(Resource.WorkOrderDetail_MyJobs)].Value }
        };

        return Modal.ShowAsync<TechnicianTaskCalendarSummary>(parameters);
    }
}
