using Tamx.AppFront.Helper;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesDent;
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
    private List<WorkOrder>? WorkOrders;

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
        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter)
                ? string.Empty
                : $"&filter={Filter}");
        var response = await Repository.GetAsync<List<WorkOrder>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        WorkOrders = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private string GetStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetVehicleName(WorkOrder order)
    {
        return order.Vehicle?.DisplayName ?? string.Empty;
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
