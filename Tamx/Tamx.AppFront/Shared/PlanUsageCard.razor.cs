using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Shared;

public partial class PlanUsageCard
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private IJSRuntime _js { get; set; } = null!;

    private const string BaseUrl = "api/v1/plan-usage";
    private const string DefaultEmail = "soporte@nexxtplanet.net";

    private PlanUsageDTO? Usage;

    protected override async Task OnInitializedAsync()
    {
        var response = await _repository.GetAsync<PlanUsageDTO>(BaseUrl);
        if (await _responseHandler.HandleErrorAsync(response)) return;

        Usage = response.Response;
    }

    private string UsedOf(int used, int limit)
        => limit == 0 ? used.ToString("N0") : string.Format(Localizer["Plan_UsedOf"], used.ToString("N0"), limit.ToString("N0"));

    private static int Percent(int used, int limit) => limit == 0 ? 0 : Math.Min(100, used * 100 / limit);

    private string Message => string.Format(Localizer["Plan_PaymentMessage"], Usage!.CorporationName, Usage.PlanName);

    private async Task RequestByWhatsappAsync()
        => await _js.InvokeVoidAsync("open", $"https://wa.me/{Usage!.SalesPhone}?text={Uri.EscapeDataString(Message)}", "_blank");

    private async Task RequestByEmailAsync()
    {
        string email = string.IsNullOrWhiteSpace(Usage!.SalesEmail) ? DefaultEmail : Usage.SalesEmail;
        await _js.InvokeVoidAsync("open", $"mailto:{email}?subject=Tamx&body={Uri.EscapeDataString(Message)}", "_self");
    }
}
