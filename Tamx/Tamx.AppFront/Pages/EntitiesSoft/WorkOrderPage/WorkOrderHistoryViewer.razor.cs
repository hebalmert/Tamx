using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class WorkOrderHistoryViewer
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

    [Parameter]
    public Guid? WorkOrderId { get; set; }

    [Parameter]
    public Guid? WorkOrderDetailId { get; set; }

    [Parameter]
    public string ApiBaseUrl { get; set; } = "/api/v1/workorderdetails";

    [Parameter]
    public string? Title { get; set; }

    private List<WorkOrderHistory>? WorkOrderHistory;
    private List<WorkOrderDetailHistory>? DetailHistory;
    private bool IsLoading = true;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            if (WorkOrderId.HasValue)
            {
                var response = await Repository.GetAsync<List<WorkOrderHistory>>(
                    $"/api/v1/workorders/{WorkOrderId.Value}/history");

                if (!await Responses.HandleErrorAsync(response))
                {
                    WorkOrderHistory = response.Response;
                }
            }
            else if (WorkOrderDetailId.HasValue)
            {
                var response = await Repository.GetAsync<List<WorkOrderDetailHistory>>(
                    $"{ApiBaseUrl}/{WorkOrderDetailId.Value}/history");

                if (!await Responses.HandleErrorAsync(response))
                {
                    DetailHistory = response.Response;
                }
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    private string GetStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetDetailStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string ToLocalDate(DateTime date)
    {
        return date.ToLocalTime().ToString("MM/dd/yyyy HH:mm");
    }

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
