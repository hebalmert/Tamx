using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesBilling;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesBilling.SellPage;

public partial class DetailsSell
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter]
    public Guid Id { get; set; }

    private Sell? Sell;
    private List<SellDetail>? SellItems;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<Sell>($"/api/v1/sells/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/sells");
            return;
        }

        Sell = response.Response;
        SellItems = Sell?.SellDetails?
            .OrderBy(item => item.ServiceName)
            .ToList() ?? [];
        await InvokeAsync(StateHasChanged);
    }

    private string GetCreatedDate()
    {
        return Sell == null
            ? string.Empty
            : Sell.DateCreated.ToLocalTime().ToString("MM/dd/yyyy HH:mm");
    }

    private string GetStatusText()
    {
        if (Sell?.Cancelled == true)
        {
            return Localizer["Cancelled"];
        }

        return Sell?.Paid == true
            ? Localizer["Paid"]
            : Localizer["PendingPayment"];
    }

    private string GetStatusCss()
    {
        if (Sell?.Cancelled == true)
        {
            return "badge bg-danger fs-6";
        }

        return Sell?.Paid == true
            ? "badge bg-success fs-6"
            : "badge bg-secondary fs-6";
    }

    private void Return()
    {
        Navigation.NavigateTo("/sells");
    }
}
