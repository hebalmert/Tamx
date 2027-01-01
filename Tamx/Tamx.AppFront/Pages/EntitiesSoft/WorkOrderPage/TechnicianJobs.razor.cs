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
    private int TotalRecords;
    private int PendingCount;
    private int InProgressCount;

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
        TotalRecords = ReadHeader(response.HttpResponseMessage, "Counting");
        PendingCount = ReadHeader(response.HttpResponseMessage, "PendingCount");
        InProgressCount = ReadHeader(response.HttpResponseMessage, "InProgressCount");
        await InvokeAsync(StateHasChanged);
    }

    private static int ReadHeader(HttpResponseMessage message, string name)
    {
        return message.Headers.TryGetValues(name, out var values)
            && int.TryParse(values.FirstOrDefault(), out int number)
                ? number
                : 0;
    }

    private async Task ShowStatusModalAsync(WorkOrderDetail detail, int tab)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", detail.WorkOrderDetailId },
            { "InitialTab", tab },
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

    private string GetStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetStatusCssClass(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "is-pending",
            WorkOrderDetailStatus.Done => "is-off",
            _ => "is-on"
        };
    }

    private static string GetVehicleName(WorkOrderDetail detail)
    {
        return detail.WorkOrder?.VehicleLabel ?? string.Empty;
    }
}
