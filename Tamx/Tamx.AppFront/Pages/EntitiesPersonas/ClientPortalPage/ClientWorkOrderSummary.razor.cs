using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.DomainLogic.EntitiesPortalDTO;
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

    private PortalOrderDetailDTO? WorkOrder;
    private bool IsLoading = true;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var response = await Repository.GetAsync<PortalOrderDetailDTO>(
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

    private string GetWorkOrderStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetDetailStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetStatusCss(WorkOrderStatus status)
    {
        return status switch
        {
            WorkOrderStatus.Done => "is-on",
            WorkOrderStatus.Cancelled => "is-off",
            _ => "is-pending"
        };
    }

    private static string GetDetailStatusCss(WorkOrderDetailStatus status)
    {
        return status == WorkOrderDetailStatus.Done ? "is-on" : "is-pending";
    }
}
