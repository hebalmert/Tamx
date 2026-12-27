using CurrieTechnologies.Razor.SweetAlert2;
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

public partial class TechnicianJobs
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    private const int PageSize = 15;
    private List<WorkOrderDetail>? Jobs;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private Task SelectedPage(int page)
    {
        return LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        string url = $"/api/v1/technicianjobs?page={page}&recordsnumber={PageSize}";

        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Filter}";
        }

        var response = await Repository.GetAsync<List<WorkOrderDetail>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/tech-dashboard");
            return;
        }

        Jobs = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowStatusModalAsync(WorkOrderDetail detail)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", detail.WorkOrderDetailId },
            { "CurrentStatus", detail.Status },
            { "ApiBaseUrl", "/api/v1/technicianjobs" },
            { "ServiceName", detail.ServiceClient?.ServiceName ?? string.Empty },
            { "OrderInfo", $"#{detail.WorkOrder?.WorkOrderNumber} · {detail.WorkOrder?.VehiclePlate ?? detail.WorkOrder?.Vehicle?.Plate}" },
            { "Title", Localizer[nameof(Resource.WorkOrder_ChangeStatus)].Value }
        };

        await Modal.ShowAsync<ChangeWorkOrderDetailStatus>(parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.msg_UpdateSuccessTitle)],
                    Localizer[nameof(Resource.msg_UpdateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private Task ShowHistoryAsync(Guid id)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", id },
            { "ApiBaseUrl", "/api/v1/technicianjobs" },
            { "Title", Localizer[nameof(Resource.WorkOrderDetail_History)].Value }
        };

        return Modal.ShowAsync<WorkOrderHistoryViewer>(parameters);
    }

    private string GetStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetStatusCssClass(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "badge bg-warning text-dark border-0",
            WorkOrderDetailStatus.InProgress => "badge bg-primary border-0",
            WorkOrderDetailStatus.Testing => "badge bg-info text-dark border-0",
            WorkOrderDetailStatus.Done => "badge bg-success border-0",
            _ => "badge bg-secondary border-0"
        };
    }

    private static string GetClientName(WorkOrderDetail detail)
    {
        return string.IsNullOrWhiteSpace(detail.WorkOrder?.Client?.BusinessName)
            ? $"{detail.WorkOrder?.Client?.FirstName} {detail.WorkOrder?.Client?.LastName}".Trim()
            : detail.WorkOrder.Client.BusinessName;
    }

    private static string GetVehicleName(WorkOrderDetail detail)
    {
        return detail.WorkOrder?.VehicleLabel ?? string.Empty;
    }
}
