using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

public partial class TechnicianJobHistory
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

    private const int PageSize = 15;
    private List<WorkOrderDetail>? Jobs;
    private List<GuidItemModel>? Technicians;
    private DateTime? DateStart;
    private DateTime? DateEnd;
    private Guid TechnicianId;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadTechniciansAsync();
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

    private Task ApplyFiltersAsync()
    {
        return LoadAsync();
    }

    private async Task ClearFiltersAsync()
    {
        DateStart = null;
        DateEnd = null;
        TechnicianId = Guid.Empty;
        Filter = string.Empty;
        await LoadAsync();
    }

    private async Task LoadTechniciansAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>(
            "/api/v1/schedule/technician-options");

        if (await Responses.HandleErrorAsync(response))
        {
            Technicians = [];
            return;
        }

        Technicians = response.Response ?? [];
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        string url = $"/api/v1/technicianjobhistory?page={page}&recordsnumber={PageSize}";

        if (DateStart.HasValue)
        {
            url += $"&datestart={DateStart.Value:yyyy-MM-dd}";
        }

        if (DateEnd.HasValue)
        {
            url += $"&dateend={DateEnd.Value:yyyy-MM-dd}";
        }

        if (TechnicianId != Guid.Empty)
        {
            url += $"&guidid={TechnicianId}";
        }

        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Uri.EscapeDataString(Filter)}";
        }

        var response = await Repository.GetAsync<List<WorkOrderDetail>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Jobs = [];
            await InvokeAsync(StateHasChanged);
            return;
        }

        Jobs = response.Response ?? [];
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private Task ShowHistoryAsync(Guid id)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", id },
            { "ApiBaseUrl", "/api/v1/technicianjobhistory" },
            { "Title", Localizer[nameof(Resource.WorkOrderDetail_History)].Value }
        };

        return Modal.ShowAsync<WorkOrderHistoryViewer>(parameters);
    }

    private string GetStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetClientName(WorkOrderDetail detail)
    {
        return string.IsNullOrWhiteSpace(detail.WorkOrder?.Client?.BusinessName)
            ? $"{detail.WorkOrder?.Client?.FirstName} {detail.WorkOrder?.Client?.LastName}".Trim()
            : detail.WorkOrder.Client.BusinessName;
    }

    private static string GetTechnicianName(WorkOrderDetail detail)
    {
        return $"{detail.Technician?.FirstName} {detail.Technician?.LastName}".Trim();
    }

    private static string GetCompletedDate(WorkOrderDetail detail)
    {
        DateTime? completedDate = detail.History?
            .Where(item => item.Status == WorkOrderDetailStatus.Done)
            .Max(item => (DateTime?)item.DateCreated);

        return completedDate?.ToLocalTime().ToString("MM/dd/yyyy HH:mm")
            ?? string.Empty;
    }
}
