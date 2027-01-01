using Asp.Versioning;
using Asp.Versioning.Conventions;
using Tamx.AppBack.Data;
using Tamx.AppBack.DependencyInjection;
using Tamx.AppBack.LoadCountries;
using Tamx.AppInfra;
using Tamx.DomainLogic.SettingModels;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using AppUser = Tamx.Domain.Entities.User;

var builder = WebApplication.CreateBuilder(args);

//Localización para manejar sistemas de multilenguaje y centrar repuestas
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddSingleton<IStringLocalizerFactory, ResourceManagerStringLocalizerFactory>();
builder.Services.AddSingleton(typeof(IStringLocalizer<>), typeof(StringLocalizer<>));
builder.Services.AddSingleton<IStringLocalizer>(sp =>
{
    var factory = sp.GetRequiredService<IStringLocalizerFactory>();
    return factory.Create("Resource", typeof(Resource).Assembly.GetName().Name!);
});

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = new[] { "es", "en" }.Select(c => new CultureInfo(c)).ToList();
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.RequestCultureProviders = new List<IRequestCultureProvider>
        {
            new QueryStringRequestCultureProvider(),
            new AcceptLanguageHeaderRequestCultureProvider(),
            new CookieRequestCultureProvider()
        };
});

// Controllers
builder.Services.AddControllers(options => options.Filters.Add<Tamx.AppBack.Helper.CleanNavigationsFilter>())
    .AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

// API Versioning
builder.Services.AddApiVersioning(options =>
{
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.ReportApiVersions = true;
})
.AddMvc(options =>
{
    options.Conventions.Add(new VersionByNamespaceConvention());
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// -----------------------------------------------------------------------------
// INICIO: DOCUMENTACIÓN OPENAPI Y SWAGGER POR VERSIÓN DE LA API
// -----------------------------------------------------------------------------
// Microsoft.AspNetCore.OpenApi genera un documento independiente por versión.
// Asp.Versioning asigna en ApiDescription.GroupName valores como "v1" y "v2";
// ShouldInclude usa ese grupo para no mezclar endpoints de versiones diferentes.
builder.Services.AddOpenApi("v1", options =>
{
    options.ShouldInclude = description => description.GroupName == "v1";

    // Completa la información y agrega la autenticación JWT al documento v1.
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "Tamx Backend API",
            Version = "v1",
            Description = "Servicios de administración SaaS y seguridad de Tamx."
        };

        AddJwtSecurityToOpenApiDocument(document);
        return Task.CompletedTask;
    });
});

// Se registra v2 desde ahora para que Swagger la muestre cuando se agreguen
// controladores [ApiVersion("2.0")], sin reestructurar esta configuración.
builder.Services.AddOpenApi("v2", options =>
{
    options.ShouldInclude = description => description.GroupName == "v2";

    // Completa la información y agrega la autenticación JWT al documento v2.
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "Tamx Backend API",
            Version = "v2",
            Description = "Servicios de administración SaaS y seguridad de Tamx."
        };

        AddJwtSecurityToOpenApiDocument(document);
        return Task.CompletedTask;
    });
});
// -----------------------------------------------------------------------------
// FIN: DOCUMENTACIÓN OPENAPI Y SWAGGER POR VERSIÓN DE LA API
// -----------------------------------------------------------------------------

// JWT Authentication
var jwtKey = builder.Configuration["jwtKey"];
if (string.IsNullOrEmpty(jwtKey))
    throw new InvalidOperationException("'jwtKey' no está definido en la configuración.");

builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

//Conexion de la Base de Datos SQL Server usando Entity Framework Core.  Aca Podemos cambiar el tipo de Conexion a otra BD
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrEmpty(connectionString))
    throw new InvalidOperationException("La cadena de conexión 'DefaultConnection' no está definida.");

//Inyectamos el Contexto desde AppInfra y establecemos AppBack como el proyecto de migraciones y Update-Database
builder.Services.AddDbContext<DataContext>(x =>
    x.UseSqlServer(connectionString, option => option.MigrationsAssembly("Tamx.AppBacken")));

//Identity Como vamos a menajar los usuarios y roles dentro del sistema, las validaciones de los mismos
builder.Services.AddIdentity<AppUser, IdentityRole>(cfg =>
{
    cfg.Tokens.AuthenticatorTokenProvider = TokenOptions.DefaultAuthenticatorProvider;
    cfg.SignIn.RequireConfirmedEmail = false;
    cfg.User.RequireUniqueEmail = true;
    cfg.Password.RequireDigit = false;
    cfg.Password.RequiredUniqueChars = 0;
    cfg.Password.RequireLowercase = false;
    cfg.Password.RequireNonAlphanumeric = false;
    cfg.Password.RequireUppercase = false;
    cfg.Lockout.MaxFailedAccessAttempts = 3;
    cfg.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    cfg.Lockout.AllowedForNewUsers = true;
}).AddDefaultTokenProviders()
  .AddEntityFrameworkStores<DataContext>();

//Configuraciones de sistemas IOption para inyectar en Proyectos fuera de AppBack dentro del Solution Aban.
builder.Services.Configure<SendGridSettings>(builder.Configuration.GetSection("SendGrid"));
builder.Services.Configure<SecretProtectionSettings>(builder.Configuration.GetSection("SecretProtection"));
builder.Services.Configure<ImgSetting>(builder.Configuration.GetSection("ImgSoftware"));
builder.Services.Configure<AzureSetting>(builder.Configuration.GetSection("ConnectionStrings"));
builder.Services.Configure<JwtKeySetting>(options => options.jwtKey = jwtKey);

//Ejecucion de serivicios especiales cada vez que hagamos un Pusho del App ha hosting, forma de cargar datos iniciales
builder.Services.AddTransient<SeedDb>();

//Creacion de un servicio para llenado de Pais, Estado, Ciudad desde un API de terceros
builder.Services.AddScoped<IApiService, ApiService>();

//Servicio para pase de HttpContext y poder manejar las respuestas de Multilenguaje sin problemas el los servicios
builder.Services.AddHttpContextAccessor();

//Manejo de Cache en memoria para optimizar respuestas y cargas de datos frecuentes se puede usar en Clases Abtractas.
builder.Services.AddMemoryCache();

//Clases donde vamos a tener la implementacion de Services de UnitOfWork y Services ademas de Servicios Inyectables especiales.
//Esto se hace para evitar saturar el Program.cs y mantener un codigo mas ordenado
InfraRegistration.AddInfraRegistration(builder.Services, builder.Configuration);
UnitOfWorkRegistration.AddUnitOfWorkRegistration(builder.Services);

//CORS permitir solicitudes desde el Frontend y establecemos la URL que podra acceder a este Backend
//"Totalpages", "Counting"   manjamos por los Headers la paginacion, de esa manera no tenemos que hacer consultas alternas para obtener esos datos
string? frontUrl = builder.Configuration["UrlFrontend"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin", builder =>
    {
        builder.WithOrigins("https://localhost:7208",
            "https://spixappfront-hkcygbatbpgudfby.canadacentral-01.azurewebsites.net",
            "http://localhost:3034")
               .AllowAnyHeader()
               .AllowAnyMethod()
               .WithExposedHeaders(new[] { "Totalpages", "Counting" });
    });
});

//Lo que es publico tiene tope de intentos por direccion IP
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    static void AddByIp(RateLimiterOptions limiter, string policy, int permits)
    {
        limiter.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(10) }));
    }

    AddByIp(options, "signup", 10);
    AddByIp(options, "lookup", 120);
});

var app = builder.Build();

// Localización
var localizationOptions = app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;
app.UseRequestLocalization(localizationOptions);

//Seeder con manejo de errores
try
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<SeedDb>();
    await seeder.SeedAsync();
    Console.WriteLine("Seeder ejecutado correctamente");
}
catch (Exception ex)
{
    Console.WriteLine($"Error en Seeder: {ex.Message}");

}

// -----------------------------------------------------------------------------
// INICIO: ENDPOINTS OPENAPI E INTERFAZ SWAGGER
// -----------------------------------------------------------------------------
// La documentación se publica solamente en desarrollo para no exponer la
// estructura interna de la API en ambientes productivos.
if (app.Environment.IsDevelopment())
{
    // Publica los documentos como /openapi/v1.json y /openapi/v2.json.
    app.MapOpenApi("/openapi/{documentName}.json");

    // Swagger UI consume los documentos de Microsoft.AspNetCore.OpenApi.
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Tamx Backend API";
        options.SwaggerEndpoint("/openapi/v1.json", "Tamx Backend API v1");
        options.SwaggerEndpoint("/openapi/v2.json", "Tamx Backend API v2");
        options.DisplayRequestDuration();
    });
}
// -----------------------------------------------------------------------------
// FIN: ENDPOINTS OPENAPI E INTERFAZ SWAGGER
// -----------------------------------------------------------------------------

app.UseCors("AllowSpecificOrigin");
app.UseHttpsRedirection();

// En desarrollo no se cachea el front: evita mezclar un index.html viejo con otro build.
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        bool esRuntime = context.Request.Path.StartsWithSegments("/_framework");
        bool esDocumento = context.Request.Path == "/" || !Path.HasExtension(context.Request.Path.Value);

        string ruta = context.Request.Path.Value ?? string.Empty;
        bool esEstatico = ruta.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            || ruta.EndsWith(".js", StringComparison.OrdinalIgnoreCase);

        if (esRuntime || esDocumento || esEstatico)
        {
            context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            context.Response.Headers.Pragma = "no-cache";
        }

        await next();
    });
}

// Hosted en .NET 9+: UseStaticFiles sirve index.html y los archivos sueltos del wwwroot;
// MapStaticAssets sirve /_framework. La forma de .NET 8 (UseBlazorFrameworkFiles) deja el splash pegado.
// "no-cache" = el navegador guarda el archivo pero pregunta siempre si cambio.
// Si no cambio recibe un 304; si cambio baja el nuevo. Asi no hay que versionar a mano.
var staticFiles = new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
};

app.UseStaticFiles(staticFiles);
app.MapStaticAssets();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// Cualquier ruta que no sea /api ni un archivo -> el front Blazor
app.MapFallbackToFile("index.html", staticFiles);

app.Run();

// -----------------------------------------------------------------------------
// MÉTODO AUXILIAR: AUTENTICACIÓN JWT PARA LOS DOCUMENTOS OPENAPI
// -----------------------------------------------------------------------------
// Agrega el botón Authorize de Swagger y aplica el esquema Bearer a todas las
// operaciones. Swagger enviará el token en el encabezado Authorization.
static void AddJwtSecurityToOpenApiDocument(OpenApiDocument document)
{
    const string securitySchemeName = "Bearer";

    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes[securitySchemeName] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Escriba solamente el token JWT. Swagger agregará el prefijo Bearer automáticamente."
    };

    document.Security ??= new List<OpenApiSecurityRequirement>();
    document.Security.Add(new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(securitySchemeName, document, null)] = new List<string>()
    });
}
