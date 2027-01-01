using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Pages.EntitiesPersonas.ClientPortalPage;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class ClientWorkOrderCalendar
{
    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private Task ShowWorkOrderSummaryAsync(Guid workOrderId)
    {
        //Los avisos de disponibilidad no abren nada
        if (workOrderId == Guid.Empty) return Task.CompletedTask;

        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", workOrderId },
            { "Title", Localizer[nameof(Resource.WorkOrder_DetailsTitle)].Value }
        };

        return Modal.ShowAsync<ClientWorkOrderSummary>(parameters);
    }
}
