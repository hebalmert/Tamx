using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class WorkOrderCalendarSummary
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

    [Parameter, EditorRequired]
    public Guid WorkOrderId { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private WorkOrder? WorkOrder;
    private bool IsLoading = true;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var response = await Repository.GetAsync<WorkOrder>(
                $"/api/v1/workorders/{WorkOrderId}");

            if (!await Responses.HandleErrorAsync(response))
            {
                WorkOrder = response.Response;
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task NavigateToWorkOrderAsync()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
        Navigation.NavigateTo($"/workorders/details/{WorkOrderId}");
    }

    private Task ReturnAsync()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }

    private string GetClientName()
    {
        return string.IsNullOrWhiteSpace(WorkOrder?.Client?.BusinessName)
            ? $"{WorkOrder?.Client?.FirstName} {WorkOrder?.Client?.LastName}".Trim()
            : WorkOrder.Client.BusinessName;
    }

    private string GetVehicleName()
    {
        return WorkOrder?.Vehicle?.DisplayName ?? string.Empty;
    }

    private string GetDateCreated()
    {
        return WorkOrder?.DateCreated?.ToLocalTime().ToString("MM/dd/yyyy HH:mm")
            ?? string.Empty;
    }

    private string GetStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetPriorityName(WorkOrderPriority priority)
    {
        return EnumMultilLanguage.GetLocalizedName(priority);
    }

    private static string GetStatusCssClass(WorkOrderStatus status)
    {
        return status switch
        {
            WorkOrderStatus.Draft => "badge bg-secondary fs-6",
            WorkOrderStatus.Received => "badge bg-warning text-dark fs-6",
            WorkOrderStatus.Testing => "badge bg-info text-dark fs-6",
            WorkOrderStatus.InProgress => "badge bg-primary fs-6",
            WorkOrderStatus.Done => "badge bg-success fs-6",
            WorkOrderStatus.Cancelled => "badge bg-dark fs-6",
            _ => "badge bg-secondary fs-6"
        };
    }
}
