using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.DomainLogic.EnumTypes;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class TechnicianCalendar
{
    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationStateTask { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    private bool ShowFilter;

    private string PageName => Localizer[ShowFilter ? nameof(Resource.TechnicianCalendar) : nameof(Resource.Tech_MyCalendar)];

    protected override async Task OnInitializedAsync()
    {
        //El tecnico solo ve lo suyo: no necesita elegir tecnico
        AuthenticationState state = await AuthenticationStateTask;
        ShowFilter = !state.User.IsInRole("Technician");
    }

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
