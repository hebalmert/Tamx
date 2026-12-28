using Mapster;
using MapsterMapper;
using Tamx.AppBack.VehicleCatalog;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Mappings;
using Tamx.AppInfra.SecretProtection;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppInfra.UtilityTools;
using Tamx.xFiles.ExcelHelper;
using Tamx.xFiles.FileHelper;
using Tamx.xFiles.QRgenerate;
using Tamx.xFiles.SignatureHelper;
using Tamx.xNotification.Implements;
using Tamx.xNotification.Interfaces;

namespace Tamx.AppBack.DependencyInjection
{
    public class InfraRegistration
    {
        public static void AddInfraRegistration(IServiceCollection services, IConfiguration config)
        {
            // Manejo de Errores
            services.AddScoped<HttpErrorHandler>();

            //Para generacion del QR para hacer visitas rapidas de Pacientes.
            services.AddSingleton<IQRService, QRService>();

            // Catálogo dinámico de vehículos y consulta individual de VIN
            services.AddHttpClient<IVehicleCatalogApiService, VehicleCatalogApiService>();

            // Manejo de transacciones por request
            services.AddScoped<ITransactionManager, TransactionManager>();

            // Utilidades para manejo de Imagenes o Archivos xFiles
            services.AddScoped<IFileStorage, FileStorage>();
            services.AddScoped<IPdfSignatureService, PdfSignatureService>();
            services.AddScoped<IWorkOrderAcceptancePdfService, WorkOrderAcceptancePdfService>();
            services.AddScoped<IInventoryVoucherPdfService, InventoryVoucherPdfService>();
            services.AddScoped<IInvoicePdfService, InvoicePdfService>();
            services.AddScoped<IPaymentTicketPdfService, PaymentTicketPdfService>();
            services.AddScoped<IExcelExporter, ExcelExporter>();
            services.AddScoped<Tamx.xFiles.ReportHelper.ICashReportExportService, Tamx.xFiles.ReportHelper.CashReportExportService>();


            // Utilidades para autenticación y gestión de usuarios
            services.AddScoped<IUserHelper, UserHelper>();

            // Herramientas generales sin estado
            services.AddTransient<IUtilityTools, UtilityTools>();

            // Multilenguaje para opciones de enums
            services.AddScoped<IEnumMultilLanguageService, EnumMultilLanguageService>();

            // Servicio de envío de correos
            services.AddScoped<ISecretProtector, AesSecretProtector>();
            services.AddTransient<IEmailDeliveryService, EmailDeliveryService>();
            services.AddTransient<IEmailHelper, EmailHelper>();

            // Configuración y mapeo con Mapster
            MapsterConfig.RegisterMappings();
            services.AddSingleton(TypeAdapterConfig.GlobalSettings);
            services.AddScoped<IMapper, ServiceMapper>();
            services.AddScoped<IMapperService, MapperService>();
        }
    }
}



