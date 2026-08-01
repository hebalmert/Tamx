using Microsoft.AspNetCore.Components;
using Tamx.DomainLogic.EntitiesDashboardDTO;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages;

public partial class SaasDashboard
{
    [Inject] private IRepository Repository { get; set; } = null!;

    private bool IsLoading = true;
    private int TotalCorporations;
    private int ActiveCorporations;

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await Repository.GetAsync<SaasDashboardSummaryDto>("api/v1/saas-dashboard/summary");
        if (!responseHttp.Error && responseHttp.Response is not null)
        {
            TotalCorporations = responseHttp.Response.TotalCorporations;
            ActiveCorporations = responseHttp.Response.ActiveCorporations;
        }

        IsLoading = false;
    }
}
