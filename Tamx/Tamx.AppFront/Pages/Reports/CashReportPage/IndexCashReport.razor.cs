using Tamx.AppFront.Helper;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.Reports.CashReportPage;

public partial class IndexCashReport
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private const string BaseUrl = "api/v1/reports/cash";
    private const string ExcelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    //La caja abre con el dia de hoy
    private DateTime From = DateTime.Today;
    private DateTime To = DateTime.Today;
    private int Method;

    private List<IntItemModel>? Methods;
    private CashReportDTO? Report;

    private static int Offset => (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

    private string Query => $"datestart={From:yyyy-MM-dd}&dateend={To:yyyy-MM-dd}&method={Method}&offset={Offset}";

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<IntItemModel>>($"{BaseUrl}/methods");
        if (await Responses.HandleErrorAsync(response)) return;

        Methods = response.Response;
        await LoadAsync();
    }

    private void MethodChanged(ChangeEventArgs args)
    {
        Method = int.TryParse(args.Value?.ToString(), out int value) ? value : 0;
    }

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<CashReportDTO>($"{BaseUrl}?{Query}");
        if (await Responses.HandleErrorAsync(response)) return;

        Report = response.Response;
    }

    private async Task PdfAsync()
    {
        var response = await Repository.GetFileAsync($"{BaseUrl}/pdf?{Query}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "caja.pdf");
    }

    private async Task ExcelAsync()
    {
        var response = await Repository.GetFileAsync($"{BaseUrl}/excel?{Query}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("downloadFile", "caja.xlsx", ExcelType, Convert.ToBase64String(response.Response!));
    }

    private static string Pill(CashMovementKind kind) => kind switch
    {
        CashMovementKind.Technician => "is-pending",
        CashMovementKind.Payroll => "is-off",
        _ => "is-on"
    };
}
