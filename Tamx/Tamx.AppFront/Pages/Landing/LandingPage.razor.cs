using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using System.Globalization;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Landing;

public partial class LandingPage
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private AuthenticationStateProvider _authProvider { get; set; } = null!;
    [Inject] private NavigationManager _navigation { get; set; } = null!;
    [Inject] private IJSRuntime _js { get; set; } = null!;

    private const string BaseUrl = "api/v1/public-signup";
    private const string VideosUrl = "https://www.youtube.com/playlist?list=PLYmt0-3SMvPg";
    private const string DefaultEmail = "soporte@nexxtplanet.net";

    private record Item(string Icon, string Title, string Text, string? Image = null);

    private static readonly Item[] Features =
    [
        new("fa fa-clipboard-list", "Lp_F_Orders", "Lp_F_Orders_Text"),
        new("fa fa-car", "Lp_F_Vehicles", "Lp_F_Vehicles_Text"),
        new("fa fa-boxes-stacked", "Lp_F_Inventory", "Lp_F_Inventory_Text"),
        new("fa fa-file-invoice-dollar", "Lp_F_Billing", "Lp_F_Billing_Text"),
        new("fa fa-user-gear", "Lp_F_Technicians", "Lp_F_Technicians_Text"),
        new("fa fa-money-check-dollar", "Lp_F_Payroll", "Lp_F_Payroll_Text"),
        new("fa fa-calendar-days", "Lp_F_Calendar", "Lp_F_Calendar_Text"),
        new("fa fa-shield-halved", "Lp_F_Security", "Lp_F_Security_Text")
    ];

    private static readonly Item[] Tour =
    [
        new("fa fa-gauge-high", "Lp_TourPanel", "Lp_TourPanel_Text", "panel"),
        new("fa fa-car-side", "Lp_TourReception", "Lp_TourReception_Text", "recepcion"),
        new("fa fa-clipboard-list", "Lp_TourOrder", "Lp_TourOrder_Text", "orden"),
        new("fa fa-screwdriver-wrench", "Lp_TourTech", "Lp_TourTech_Text", "tecnico"),
        new("fa fa-boxes-stacked", "Lp_TourStock", "Lp_TourStock_Text", "inventario"),
        new("fa fa-hand-holding-dollar", "Lp_TourReceivables", "Lp_TourReceivables_Text", "cobros"),
        new("fa fa-cash-register", "Lp_TourCash", "Lp_TourCash_Text", "caja"),
        new("fa fa-user", "Lp_TourClient", "Lp_TourClient_Text", "cliente")
    ];

    private static readonly Item[] Flow =
    [
        new("fa fa-car-side", "Lp_FlowReceive", "Lp_FlowReceive_Text"),
        new("fa fa-clipboard-check", "Lp_FlowAssign", "Lp_FlowAssign_Text"),
        new("fa fa-screwdriver-wrench", "Lp_FlowRepair", "Lp_FlowRepair_Text"),
        new("fa fa-sack-dollar", "Lp_FlowCharge", "Lp_FlowCharge_Text")
    ];

    private static readonly Item[] Portals =
    [
        new("fa fa-user-tie", "Lp_PortalAdmin", "Lp_PortalAdmin_Text"),
        new("fa fa-screwdriver-wrench", "Lp_PortalTechnician", "Lp_PortalTechnician_Text"),
        new("fa fa-user", "Lp_PortalClient", "Lp_PortalClient_Text")
    ];

    private static IEnumerable<Item> Strip => Features;

    private LandingDTO? Landing;
    private int TourIndex;
    private bool ShowVideo;
    private bool Annual;
    private bool ShowSignup;

    protected override async Task OnInitializedAsync()
    {
        //Quien ya tiene sesion va directo a su panel
        var authState = await _authProvider.GetAuthenticationStateAsync();
        if (authState.User.Identity?.IsAuthenticated == true)
        {
            _navigation.NavigateTo(DashboardRoute.For(authState.User));
            return;
        }

        var response = await _repository.GetAsync<LandingDTO>($"{BaseUrl}/landing");
        if (await _responseHandler.HandleErrorAsync(response))
        {
            Landing = new LandingDTO();
            return;
        }

        Landing = response.Response;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        //Marca lo nuevo para que aparezca al llegar con el scroll
        await _js.InvokeVoidAsync("tamxLanding.reveal");
    }

    private async Task ScrollToAsync(string id) => await _js.InvokeVoidAsync("tamxLanding.scrollTo", id);

    private void SelectTour(int index) => TourIndex = index;

    private void OpenSignup() => ShowSignup = true;

    private void CloseSignup() => ShowSignup = false;

    private void GoToLogin() => _navigation.NavigateTo("/login");

    private async Task OpenWhatsappAsync()
    {
        string text = Uri.EscapeDataString(Localizer["Lp_WhatsappText"]);
        await _js.InvokeVoidAsync("open", $"https://wa.me/{Landing!.SalesPhone}?text={text}", "_blank");
    }

    private async Task OpenEmailAsync()
    {
        string email = string.IsNullOrWhiteSpace(Landing?.SalesEmail) ? DefaultEmail : Landing.SalesEmail;
        await _js.InvokeVoidAsync("open", $"mailto:{email}?subject=Tamx", "_self");
    }

    private async Task OpenVideosAsync() => await _js.InvokeVoidAsync("open", VideosUrl, "_blank");

    // ---------- Planes: todo sale de la pantalla de Planes ----------

    //El segundo de los pagos es el que se resalta
    private bool IsFeatured(PublicPlanDTO plan)
        => Landing!.Plans.Where(x => x.Price > 0).Skip(1).FirstOrDefault()?.SoftPlanId == plan.SoftPlanId;

    //Anual: se pagan 10 meses
    private decimal PriceOf(PublicPlanDTO plan) => Annual ? plan.Price * 10 : plan.Price;

    private string PeriodOf(PublicPlanDTO plan)
    {
        if (plan.Price == 0) return string.Format(Localizer["Lp_ForMonths"], plan.Months);

        return Annual ? Localizer["Lp_PerYear"] : Localizer["Lp_PerMonth"];
    }

    private string CopOf(PublicPlanDTO plan)
    {
        if (plan.Price == 0) return Localizer["Lp_NoCard"];
        if (Landing!.UsdToCop <= 0) return string.Empty;

        var colombia = new NumberFormatInfo { NumberGroupSeparator = "." };
        decimal pesos = Math.Round(PriceOf(plan) * Landing.UsdToCop / 100) * 100;

        return $"≈ $ {pesos.ToString("N0", colombia)} COP";
    }

    private static string Money(decimal value) => value.ToString(value % 1 == 0 ? "N0" : "N2");

    private string WorkshopsOf(PublicPlanDTO plan) => plan.WorkshopLimit switch
    {
        0 => Localizer["Lp_WorkshopsAll"],
        1 => Localizer["Lp_WorkshopOne"],
        _ => string.Format(Localizer["Lp_WorkshopsMany"], plan.WorkshopLimit)
    };

    private string VehiclesOf(PublicPlanDTO plan) => plan.VehicleLimit == 0
        ? Localizer["Lp_VehiclesAll"]
        : string.Format(Localizer["Lp_VehiclesMany"], plan.VehicleLimit.ToString("N0"));

    private void PlayVideo() => ShowVideo = true;
}
