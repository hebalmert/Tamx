using System.Security.Claims;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class TechnicianTaskCalendarSummary
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationStateTask { get; set; } = null!;

    [Parameter, EditorRequired]
    public Guid WorkOrderDetailId { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private WorkOrderDetail? TaskDetail;
    private bool IsLoading = true;
    private bool CanOpenWorkOrder;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            AuthenticationState authenticationState = await AuthenticationStateTask;
            ClaimsPrincipal user = authenticationState.User;
            CanOpenWorkOrder = user.IsInRole("Administrator")
                || user.IsInRole("Auxiliar");

            var response = await Repository.GetAsync<WorkOrderDetail>(
                $"/api/v1/schedule/technician-tasks/{WorkOrderDetailId}");

            if (!await Responses.HandleErrorAsync(response))
            {
                TaskDetail = response.Response;
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task NavigateToWorkOrderAsync()
    {
        if (TaskDetail == null)
        {
            return;
        }

        Guid workOrderId = TaskDetail.WorkOrderId;
        await Modal.CloseAsync(ModalResult.Cancel());
        Navigation.NavigateTo($"/workorders/details/{workOrderId}");
    }

    private Task ReturnAsync()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }

    private string GetStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetTechnicianName()
    {
        return $"{TaskDetail?.Technician?.FirstName} {TaskDetail?.Technician?.LastName}".Trim();
    }

    private string GetClientName()
    {
        return string.IsNullOrWhiteSpace(TaskDetail?.WorkOrder?.Client?.BusinessName)
            ? $"{TaskDetail?.WorkOrder?.Client?.FirstName} {TaskDetail?.WorkOrder?.Client?.LastName}".Trim()
            : TaskDetail.WorkOrder.Client.BusinessName;
    }

    private string GetVehicleName()
    {
        return TaskDetail?.WorkOrder?.Vehicle?.DisplayName ?? string.Empty;
    }

    private string GetShadeName()
    {
        if (TaskDetail?.ShadeOption == null)
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(TaskDetail.ShadeOption.Code)
            ? TaskDetail.ShadeOption.Name
            : $"{TaskDetail.ShadeOption.Code} - {TaskDetail.ShadeOption.Name}";
    }

    private string GetTeeth()
    {
        return string.Join(
            ", ",
            TaskDetail?.Teeth?.Select(item => item.ToothNumber) ?? []);
    }

    private static string GetStatusCssClass(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "badge bg-warning text-dark fs-6",
            WorkOrderDetailStatus.InProgress => "badge bg-primary fs-6",
            WorkOrderDetailStatus.Testing => "badge bg-info text-dark fs-6",
            WorkOrderDetailStatus.Done => "badge bg-success fs-6",
            _ => "badge bg-secondary fs-6"
        };
    }
}
