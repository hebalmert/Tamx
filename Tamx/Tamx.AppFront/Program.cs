using Blazored.LocalStorage;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront;
using Tamx.AppFront.AuthenticationProviders;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helpers.Security;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.ResponcesSec;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Localization;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(sp => new HttpClient(new ConnectionHandler()) { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
//builder.Services.AddSingleton(sp => new HttpClient { BaseAddress = new Uri("https://spixappbacken-dpfwefhghfd9fvdh.canadacentral-01.azurewebsites.net") });

// Almacenamiento Local para persistir data
builder.Services.AddBlazoredLocalStorage();

// Registrar HttpResponseHandler
builder.Services.AddScoped<HttpResponseHandler>();
builder.Services.AddScoped<InventoryVoucher>();

// Registrar IRepository como Repository
builder.Services.AddScoped<IRepository>(sp => sp.GetRequiredService<Repository>());

//Para encriptar los datos que se guardaran en LocalStorage
var cryptoConfig = new CryptoSetting(); // Ya tiene valores por defecto
builder.Services.AddSingleton(cryptoConfig);
builder.Services.AddScoped<ICryptoService>(sp =>
{
    var config = sp.GetRequiredService<CryptoSetting>();
    return new CryptoService(config);
});

// Reemplazar la configuraciÃ³n del IRepository
builder.Services.AddScoped(sp =>
{
    var authenticationProvider = sp.GetRequiredService<AuthenticationProviderJWT>();
    var httpClient = sp.GetRequiredService<HttpClient>();

    return new Repository(
        httpClient,
        async () =>
        {
            return await authenticationProvider.GetAccessTokenAsync();
        }
    );
});

//Para sistema de multilenguaje
builder.Services.AddLocalization();
builder.Services.AddSingleton<IStringLocalizer>(sp => sp.GetRequiredService<IStringLocalizer<Resource>>());
builder.Services.AddScoped<IEnumMultilLanguageService, EnumMultilLanguageService>();

// Sistema de Seguridad
builder.Services.AddAuthorizationCore();

// Manejar el SweetAlert de mensajes
builder.Services.AddSweetAlert2();

//Para manejar los Modales como MudBlazor
builder.Services.AddScoped<ModalService>();
builder.Services.AddScoped<WorkshopNotifier>();

//Para manejar valor de session por la aplicacion
builder.Services.AddScoped<ISessionServiceModel<SessionModelDTO>, SessionServiceModel<SessionModelDTO>>();

//Authentication Provider
builder.Services.AddScoped<AuthenticationProviderJWT>();
builder.Services.AddScoped<AuthenticationStateProvider, AuthenticationProviderJWT>(x => x.GetRequiredService<AuthenticationProviderJWT>());
builder.Services.AddScoped<ILoginService, AuthenticationProviderJWT>(x => x.GetRequiredService<AuthenticationProviderJWT>());

await builder.Build().RunAsync();
