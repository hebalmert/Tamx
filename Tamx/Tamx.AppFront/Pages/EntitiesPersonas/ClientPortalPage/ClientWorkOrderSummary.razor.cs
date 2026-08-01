using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPortalPage;

public partial class ClientWorkOrderSummary
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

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
                $"/api/v1/clientportal/workorders/{WorkOrderId}");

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

    private Task ReturnAsync()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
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

    private static string GetShadeName(WorkOrderDetail detail)
    {
        return detail.ShadeOption == null
            ? string.Empty
            : $"{detail.ShadeOption.Code} - {detail.ShadeOption.Name}";
    }

    private static string GetTeeth(WorkOrderDetail detail)
    {
        return string.Join(
            ", ",
            detail.Teeth?
                .OrderBy(item => item.ToothNumber)
                .Select(item => item.ToothNumber)
                ?? []);
    }

    private string GetWorkOrderStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetDetailStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetWorkOrderStatusCssClass(WorkOrderStatus status)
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

    private static string GetDetailStatusCssClass(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "badge bg-warning text-dark",
            WorkOrderDetailStatus.InProgress => "badge bg-primary",
            WorkOrderDetailStatus.Testing => "badge bg-info text-dark",
            WorkOrderDetailStatus.Done => "badge bg-success",
            _ => "badge bg-secondary"
        };
    }

    private static string ToLocalDate(DateTime date)
    {
        return date.ToLocalTime().ToString("MM/dd/yyyy HH:mm");
    }
}
