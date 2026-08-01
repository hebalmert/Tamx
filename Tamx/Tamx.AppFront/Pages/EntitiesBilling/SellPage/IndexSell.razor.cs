using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesBilling;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesBilling.SellPage;

public partial class IndexSell
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    private const string BaseUrl = "api/v1/sells";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private List<Sell>? Sells;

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
        var response = await Repository.GetAsync<List<Sell>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Sells = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private string GetStatusText(Sell sell)
    {
        if (sell.Cancelled)
        {
            return Localizer["Cancelled"];
        }

        return sell.Paid
            ? Localizer["Paid"]
            : Localizer["PendingPayment"];
    }

    private static string GetStatusCss(Sell sell)
    {
        if (sell.Cancelled)
        {
            return "badge bg-danger";
        }

        return sell.Paid
            ? "badge bg-success"
            : "badge bg-secondary";
    }

    private void NavigateToDetails(Guid id)
    {
        Navigation.NavigateTo($"/sells/details/{id}");
    }
}
