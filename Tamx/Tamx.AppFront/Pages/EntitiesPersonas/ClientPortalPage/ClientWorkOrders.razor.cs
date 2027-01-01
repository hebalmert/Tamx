using Tamx.AppFront.Helper;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPortalPage;

public partial class ClientWorkOrders
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    private const string BaseUrl = "api/v1/clientportal/workorders";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;
    private List<PortalOrderDTO>? WorkOrders;
    private ClientPortalSummaryDTO? Summary;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadSummaryAsync();
            await LoadAsync();
        }
    }

    private async Task LoadSummaryAsync()
    {
        var response = await Repository.GetAsync<ClientPortalSummaryDTO>("api/v1/clientportal/summary");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Summary = response.Response;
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
        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter)
                ? string.Empty
                : $"&filter={Uri.EscapeDataString(Filter)}");
        var response = await Repository.GetAsync<List<PortalOrderDTO>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        WorkOrders = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        TotalRecords = response.HttpResponseMessage.Headers.TryGetValues("Counting", out var counting)
            ? int.Parse(counting.First())
            : WorkOrders?.Count ?? 0;
        await InvokeAsync(StateHasChanged);
    }

    private string GetStatusName(WorkOrderStatus status)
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

    private Task ShowWorkOrderSummaryAsync(Guid workOrderId)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", workOrderId },
            { "Title", Localizer[nameof(Resource.WorkOrder_DetailsTitle)].Value }
        };

        return Modal.ShowAsync<ClientWorkOrderSummary>(parameters);
    }
}
