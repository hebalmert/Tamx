using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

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

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationStateTask { get; set; } = null!;

    private const int PageSize = 15;
    private bool CanFilterByTechnician;
    private List<JobHistoryDTO>? Jobs;
    private List<GuidItemModel>? Technicians;
    private DateTime? DateStart;
    private DateTime? DateEnd;
    private Guid TechnicianId;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var user = (await AuthenticationStateTask).User;
            CanFilterByTechnician = user.IsInRole("Administrator") || user.IsInRole("Auxiliar");

            if (CanFilterByTechnician)
            {
                await LoadTechniciansAsync();
            }

            await LoadAsync();
        }
    }

    private Task SelectedPage(int page)
    {
        return LoadAsync(page);
    }

    private Task ApplyFiltersAsync()
    {
        return LoadAsync();
    }

    private Task SearchKeyAsync(KeyboardEventArgs eventArgs)
    {
        return eventArgs.Key == "Enter" ? LoadAsync() : Task.CompletedTask;
    }

    private void TechnicianChanged(ChangeEventArgs eventArgs)
    {
        TechnicianId = Guid.TryParse(eventArgs.Value?.ToString(), out Guid id) ? id : Guid.Empty;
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
            "/api/v1/schedule/technician-options?all=true");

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

        var response = await Repository.GetAsync<List<JobHistoryDTO>>(url);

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
        TotalRecords = response.HttpResponseMessage.Headers.TryGetValues("Counting", out var counting)
            ? (int)double.Parse(counting.First())
            : Jobs.Count;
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

    private static string Initials(string name)
    {
        return string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => part[0])).ToUpper();
    }
}
