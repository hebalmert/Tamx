using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesPayment;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesGenDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages;

public partial class TechDashBoard
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationStateTask { get; set; } = null!;

    private string FirstName = string.Empty;
    private string WorkshopName = string.Empty;
    private List<WorkOrderDetail>? Jobs;
    private int PendingCount;
    private int InProgressCount;
    private decimal ToBePaid;

    private string Subtitle => string.IsNullOrEmpty(WorkshopName)
        ? Localizer[nameof(Resource.Tech_Portal)]
        : $"{Localizer[nameof(Resource.Tech_Portal)]} · {WorkshopName}";

    protected override async Task OnInitializedAsync()
    {
        AuthenticationState state = await AuthenticationStateTask;
        FirstName = state.User.FindFirst("FirstName")?.Value ?? string.Empty;

        await LoadJobsAsync();
        await LoadWorkshopAsync();
        await LoadPaymentsAsync();
    }

    private async Task LoadJobsAsync()
    {
        var response = await Repository.GetAsync<List<WorkOrderDetail>>(
            "/api/v1/technicianjobs?page=1&recordsnumber=5");

        if (await Responses.HandleErrorAsync(response))
        {
            Jobs = [];
            return;
        }

        Jobs = response.Response;
        PendingCount = ReadHeader(response.HttpResponseMessage, "PendingCount");
        InProgressCount = ReadHeader(response.HttpResponseMessage, "InProgressCount");
    }

    private async Task LoadWorkshopAsync()
    {
        var response = await Repository.GetAsync<WorkshopSessionDTO>("/api/v1/workshops/session");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        WorkshopName = response.Response?.Workshops
            .FirstOrDefault(item => item.Value == response.Response.CurrentId)?.Name ?? string.Empty;
    }

    private async Task LoadPaymentsAsync()
    {
        var response = await Repository.GetAsync<TechnicianPaymentSummaryDTO>("api/v1/technicianpayments/summary");

        if (!await Responses.HandleErrorAsync(response))
        {
            ToBePaid = response.Response?.PendingBalance ?? 0;
        }
    }

    private static int ReadHeader(HttpResponseMessage message, string name)
    {
        return message.Headers.TryGetValues(name, out var values)
            && int.TryParse(values.FirstOrDefault(), out int number)
                ? number
                : 0;
    }

    private void OpenJobs()
    {
        Navigation.NavigateTo("/technician-jobs");
    }
}
