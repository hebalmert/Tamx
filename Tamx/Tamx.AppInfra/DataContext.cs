using Tamx.Domain.EntitesSoftSec;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesEmails;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPersonas;
using Tamx.Domain.EntitiesTechnical;
using Tamx.Domain.EntitiesSchedule;
using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesPayment;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesPayroll;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace Tamx.AppInfra;

public class DataContext : IdentityDbContext<User>
{
    public DataContext(DbContextOptions options) : base(options)
    {
    }

    //EntitiesSoftSec

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioRole> UsuarioRoles => Set<UsuarioRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    //Manejo de UserRoles por Usuario

    public DbSet<UserRoleDetails> UserRoleDetails => Set<UserRoleDetails>();


    //Entities

    public DbSet<Country> Countries => Set<Country>();
    public DbSet<State> States => Set<State>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Manager> Managers => Set<Manager>();
    public DbSet<SoftPlan> SoftPlans => Set<SoftPlan>();
    public DbSet<Corporation> Corporations => Set<Corporation>();
    public DbSet<CorporationConsent> CorporationConsents => Set<CorporationConsent>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();


    //EntitiesGen
    public DbSet<Tax> Taxes => Set<Tax>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<Register> Registers => Set<Register>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<ServiceClient> ServiceClients => Set<ServiceClient>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderDetail> WorkOrderDetails => Set<WorkOrderDetail>();
    public DbSet<WorkOrderDetailPart> WorkOrderDetailParts => Set<WorkOrderDetailPart>();
    public DbSet<WorkOrderPayment> WorkOrderPayments => Set<WorkOrderPayment>();
    public DbSet<WorkOrderHistory> WorkOrderHistories => Set<WorkOrderHistory>();
    public DbSet<WorkOrderDetailHistory> WorkOrderDetailHistories => Set<WorkOrderDetailHistory>();
    public DbSet<WorkOrderDetailImage> WorkOrderDetailImages => Set<WorkOrderDetailImage>();
    public DbSet<WorkOrderAcceptance> WorkOrderAcceptances => Set<WorkOrderAcceptance>();
    public DbSet<WorkOrderEntryPhoto> WorkOrderEntryPhotos => Set<WorkOrderEntryPhoto>();

    // EntitiesInven
    public DbSet<ProductStorage> ProductStorages => Set<ProductStorage>();
    public DbSet<Workshop> Workshops => Set<Workshop>();
    public DbSet<ProductStock> ProductStocks => Set<ProductStock>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseDetail> PurchaseDetails => Set<PurchaseDetail>();

    // EntitiesSchedule
    public DbSet<WorkOrderSchedule> WorkOrderSchedules => Set<WorkOrderSchedule>();
    public DbSet<TechnicianSchedule> TechnicianSchedules => Set<TechnicianSchedule>();

    // EntitiesBilling
    public DbSet<Sell> Sells => Set<Sell>();
    public DbSet<SellDetail> SellDetails => Set<SellDetail>();

    // EntitiesPayment
    public DbSet<CxCBill> CxCBills => Set<CxCBill>();
    public DbSet<CxCBillDetail> CxCBillDetails => Set<CxCBillDetail>();
    public DbSet<CxPBill> CxPBills => Set<CxPBill>();
    public DbSet<CxPBillDetail> CxPBillDetails => Set<CxPBillDetail>();


    //EntitiesEmails
    public DbSet<EmailProviderSetting> EmailProviderSettings => Set<EmailProviderSetting>();

    //EntitiesPersonas
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    // EntitiesTechnical
    public DbSet<TecPaymentConfig> TecPaymentConfigs => Set<TecPaymentConfig>();

    // EntitiesPayroll
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<PayrollPeriod> PayrollPeriods => Set<PayrollPeriod>();
    public DbSet<PayrollDetail> PayrollDetails => Set<PayrollDetail>();
    public DbSet<PayrollSetting> PayrollSettings => Set<PayrollSetting>();


    //Esta parte nos permite tomar las configuraciones desde otra ubicacion, para mantener el codigo mas ordenado
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        //Para tomar los calores de ConfigEntities
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
