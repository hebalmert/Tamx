using Tamx.AppServiceX.InterfacesSecure;
using Tamx.AppService.InterfaceSaaS;
using Tamx.AppService.ImplementSaaS;
using Tamx.AppServiceX.InterfaceSaaS;
using Tamx.AppServiceX.ImplementSaaS;
using Tamx.UnitOfWork.ImplementSecure;
using Tamx.AppServiceX.InterfaceEntities;
using Tamx.Services.ImplementSecure;
using Tamx.ServiceX.ImplementSecure;
using Tamx.UnitOfWork.ImplementEntities;
using Tamx.AppService.InterfaceEntities;
using Tamx.AppService.InterfacesSecure;
using Tamx.Services.ImplementEntties;
using Tamx.AppService.InterfacesDashboard;
using Tamx.AppService.ImplementDashboard;
using Tamx.AppServiceX.InterfacesDashboard;
using Tamx.AppServiceX.ImplementDashboard;
using Tamx.AppService.InterfacesEmails;
using Tamx.AppService.ImplementEmails;
using Tamx.AppServiceX.InterfacesEmails;
using Tamx.AppServiceX.ImplementEmails;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppService.ImplementEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.AppServiceX.ImplementEntitiesGen;
using Tamx.AppService.InterfacePersonas;
using Tamx.AppService.ImplementPersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.AppServiceX.ImplementPersonas;
using Tamx.AppService.InterfaceTechnical;
using Tamx.AppService.ImplementTechnical;
using Tamx.AppServiceX.InterfaceTechnical;
using Tamx.AppServiceX.ImplementTechnical;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppService.ImplementEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.AppServiceX.ImplementEntitiesSoft;
using Tamx.AppService.InterfaceSchedule;
using Tamx.AppService.ImplementSchedule;
using Tamx.AppServiceX.InterfaceSchedule;
using Tamx.AppServiceX.ImplementSchedule;
using Tamx.AppService.InterfacesBilling;
using Tamx.AppService.ImplementBilling;
using Tamx.AppServiceX.InterfaceBilling;
using Tamx.AppServiceX.ImplementBilling;
using Tamx.AppService.InterfacesPayment;
using Tamx.AppService.ImplementPayment;
using Tamx.AppServiceX.InterfacePayment;
using Tamx.AppServiceX.ImplementPayment;
using Tamx.AppService.InterfacesInven;
using Tamx.AppService.ImplementInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.AppServiceX.ImplementInven;
using Tamx.AppService.InterfacePayroll;
using Tamx.AppService.ImplementPayroll;
using Tamx.AppServiceX.InterfacePayroll;
using Tamx.AppServiceX.ImplementPayroll;

namespace Tamx.AppBack.DependencyInjection
{
    public class UnitOfWorkRegistration
    {
        public static void AddUnitOfWorkRegistration(IServiceCollection services)
        {
            //EntitiesSecurities Software
            services.AddScoped<IAccountServiceX, AccountServiceX>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<ITwoFactorServiceX, TwoFactorServiceX>();
            services.AddScoped<ITwoFactorService, TwoFactorService>();
            services.AddScoped<IUserNameServiceX, UserNameServiceX>();
            services.AddScoped<IUserNameService, UserNameService>();
            services.AddScoped<IUsuarioServiceX, UsuarioServiceX>();
            services.AddScoped<IUsuarioService, UsuarioService>();
            services.AddScoped<IUsuarioRoleServiceX, UsuarioRoleServiceX>();
            services.AddScoped<IUsuarioRoleService, UsuarioRoleService>();

            //Entities
            services.AddScoped<ICountryServiceX, CountryServiceX>();
            services.AddScoped<ICountryService, CountryService>();
            services.AddScoped<IStateServiceX, StateServiceX>();
            services.AddScoped<IStateService, StateService>();
            services.AddScoped<ICityServiceX, CityServiceX>();
            services.AddScoped<ICityService, CityService>();
            services.AddScoped<IZoneServiceX, ZoneServiceX>();
            services.AddScoped<IZoneService, ZoneService>();
            services.AddScoped<ICorporationServiceX, CorporationServiceX>();
            services.AddScoped<ICorporationService, CorporationService>();
            services.AddScoped<IManagerServiceX, ManagerServiceX>();
            services.AddScoped<IManagerService, ManagerService>();
            services.AddScoped<ISoftPlanServiceX, SoftPlanServiceX>();
            services.AddScoped<ISoftPlanService, SoftPlanService>();

            //Planes, cobro y registro publico
            services.AddScoped<IPlanLimitServiceX, PlanLimitServiceX>();
            services.AddScoped<IPlanLimitService, PlanLimitService>();
            services.AddScoped<IPlatformSettingServiceX, PlatformSettingServiceX>();
            services.AddScoped<IPlatformSettingService, PlatformSettingService>();
            services.AddScoped<IPublicSignupServiceX, PublicSignupServiceX>();
            services.AddScoped<IPublicSignupService, PublicSignupService>();
            services.AddScoped<ITaxServiceX, TaxServiceX>();
            services.AddScoped<ITaxService, TaxService>();
            services.AddScoped<IDocumentTypeServiceX, DocumentTypeServiceX>();
            services.AddScoped<IDocumentTypeService, DocumentTypeService>();
            services.AddScoped<IRegisterServiceX, RegisterServiceX>();
            services.AddScoped<IRegisterService, RegisterService>();
            services.AddScoped<IServiceCategoryServiceX, ServiceCategoryServiceX>();
            services.AddScoped<IServiceCategoryService, ServiceCategoryService>();
            services.AddScoped<IServiceClientServiceX, ServiceClientServiceX>();
            services.AddScoped<IServiceClientService, ServiceClientService>();
            services.AddScoped<IProductCategoryServiceX, ProductCategoryServiceX>();
            services.AddScoped<IProductCategoryService, ProductCategoryService>();
            services.AddScoped<IProductServiceX, ProductServiceX>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IWorkOrderServiceX, WorkOrderServiceX>();
            services.AddScoped<IWorkOrderService, WorkOrderService>();
            services.AddScoped<IWorkOrderDetailServiceX, WorkOrderDetailServiceX>();
            services.AddScoped<IWorkOrderDetailService, WorkOrderDetailService>();
            services.AddScoped<IWorkOrderDetailPartServiceX, WorkOrderDetailPartServiceX>();
            services.AddScoped<IWorkOrderDetailPartService, WorkOrderDetailPartService>();
            services.AddScoped<IWorkOrderPaymentServiceX, WorkOrderPaymentServiceX>();
            services.AddScoped<IWorkOrderPaymentService, WorkOrderPaymentService>();
            services.AddScoped<IWorkOrderDetailImageServiceX, WorkOrderDetailImageServiceX>();
            services.AddScoped<IWorkOrderDetailImageService, WorkOrderDetailImageService>();
            services.AddScoped<IWorkOrderAcceptanceServiceX, WorkOrderAcceptanceServiceX>();
            services.AddScoped<IWorkOrderAcceptanceService, WorkOrderAcceptanceService>();
            services.AddScoped<IWorkOrderEntryPhotoServiceX, WorkOrderEntryPhotoServiceX>();
            services.AddScoped<IWorkOrderEntryPhotoService, WorkOrderEntryPhotoService>();
            services.AddScoped<IPurchaseServiceX, PurchaseServiceX>();
            services.AddScoped<IPurchaseService, PurchaseService>();
            services.AddScoped<ISupplierServiceX, SupplierServiceX>();
            services.AddScoped<ISupplierService, SupplierService>();
            services.AddScoped<IInventoryQueryServiceX, InventoryQueryServiceX>();
            services.AddScoped<IInventoryQueryService, InventoryQueryService>();
            services.AddScoped<IInventoryCommandServiceX, InventoryCommandServiceX>();
            services.AddScoped<IInventoryCommandService, InventoryCommandService>();
            services.AddScoped<IProductStorageServiceX, ProductStorageServiceX>();
            services.AddScoped<IProductStorageService, ProductStorageService>();
            services.AddScoped<IWorkshopServiceX, WorkshopServiceX>();
            services.AddScoped<IWorkshopService, WorkshopService>();
            services.AddScoped<IWorkshopContext, WorkshopContext>();

            // EntitiesSchedule
            services.AddScoped<IScheduleServiceX, ScheduleServiceX>();
            services.AddScoped<IScheduleService, ScheduleService>();
            services.AddScoped<IScheduleSyncService, ScheduleSyncService>();

            // EntitiesBilling
            services.AddScoped<IBillingServiceX, BillingServiceX>();
            services.AddScoped<IBillingService, BillingService>();

            // EntitiesPayment
            services.AddScoped<ICxCBillServiceX, CxCBillServiceX>();
            services.AddScoped<ICxCBillService, CxCBillService>();
            services.AddScoped<Tamx.AppService.InterfacesPayment.ICxCTicketService, Tamx.AppService.ImplementPayment.CxCTicketService>();
            services.AddScoped<Tamx.AppServiceX.InterfacePayment.ICxCTicketServiceX, Tamx.AppServiceX.ImplementPayment.CxCTicketServiceX>();
            services.AddScoped<Tamx.AppService.InterfacesPayment.ICxPTicketService, Tamx.AppService.ImplementPayment.CxPTicketService>();
            services.AddScoped<Tamx.AppServiceX.InterfacePayment.ICxPTicketServiceX, Tamx.AppServiceX.ImplementPayment.CxPTicketServiceX>();
            services.AddScoped<Tamx.AppService.InterfacesEmails.IDocumentMailService, Tamx.AppService.ImplementEmails.DocumentMailService>();
            services.AddScoped<ICxPBillServiceX, CxPBillServiceX>();
            services.AddScoped<ICxPBillService, CxPBillService>();

            // Dashboard administrativo del SaaS
            services.AddScoped<ISaasDashboardServiceX, SaasDashboardServiceX>();
            services.AddScoped<ISaasDashboardService, SaasDashboardService>();

            // Configuracion de proveedores de correo por Corporation
            services.AddScoped<IEmailProviderSettingServiceX, EmailProviderSettingServiceX>();
            services.AddScoped<IEmailProviderSettingService, EmailProviderSettingService>();

            // EntitiesPersonas
            services.AddScoped<ITechnicianServiceX, TechnicianServiceX>();
            services.AddScoped<ITechnicianService, TechnicianService>();
            services.AddScoped<IClientServiceX, ClientServiceX>();
            services.AddScoped<IClientService, ClientService>();
            services.AddScoped<IClientPortalServiceX, ClientPortalServiceX>();
            services.AddScoped<IClientPortalService, ClientPortalService>();
            services.AddScoped<IVehicleServiceX, VehicleServiceX>();
            services.AddScoped<IVehicleService, VehicleService>();
            services.AddScoped<IVehicleHistoryServiceX, VehicleHistoryServiceX>();
            services.AddScoped<IVehicleHistoryService, VehicleHistoryService>();

            // EntitiesTechnical
            services.AddScoped<ITecPaymentConfigServiceX, TecPaymentConfigServiceX>();
            services.AddScoped<ITecPaymentConfigService, TecPaymentConfigService>();

            // EntitiesPayroll
            services.AddScoped<IEmployeeServiceX, EmployeeServiceX>();
            services.AddScoped<IEmployeeService, EmployeeService>();
            services.AddScoped<IPayrollServiceX, PayrollServiceX>();
            services.AddScoped<IPayrollService, PayrollService>();
            services.AddScoped<IPayrollTicketServiceX, PayrollTicketServiceX>();
            services.AddScoped<IPayrollTicketService, PayrollTicketService>();
            services.AddScoped<IPayrollPaymentServiceX, PayrollPaymentServiceX>();
            services.AddScoped<IPayrollPaymentService, PayrollPaymentService>();

            // EntitiesReports
            services.AddScoped<Tamx.AppServiceX.InterfaceReports.ICashReportServiceX, Tamx.AppServiceX.ImplementReports.CashReportServiceX>();
            services.AddScoped<Tamx.AppService.InterfacesReports.ICashReportService, Tamx.AppService.ImplementReports.CashReportService>();
        }
    }
}
