using Microsoft.AspNetCore.Components;
using System.Globalization;
using Tamx.DomainLogic.EntitiesDashboardDTO;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages;

public partial class SaasDashboard
{
    [Inject] private IRepository Repository { get; set; } = null!;

    private bool IsLoadingMetrics = true;
    private int ActiveCorporations;
    private int InactiveCorporations;

    private int CorporationTotal => ActiveCorporations + InactiveCorporations;
    private decimal CorporationActivePercent => CorporationTotal == 0 ? 0 : Math.Round((decimal)ActiveCorporations / CorporationTotal * 100, 0);
    private decimal CorporationInactivePercent => CorporationTotal == 0 ? 0 : 100 - CorporationActivePercent;
    private string CorporationChartStyle => $"--active:{FormatCssPercent(CorporationActivePercent)}%; --suspended:{FormatCssPercent(CorporationInactivePercent)}%;";

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await Repository.GetAsync<SaasDashboardSummaryDto>("api/v1/saas-dashboard/summary");
        if (!responseHttp.Error && responseHttp.Response is not null)
        {
            ActiveCorporations = responseHttp.Response.ActiveCorporations;
            InactiveCorporations = responseHttp.Response.TotalCorporations - ActiveCorporations;
        }

        IsLoadingMetrics = false;
    }

    private static string FormatCssPercent(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
