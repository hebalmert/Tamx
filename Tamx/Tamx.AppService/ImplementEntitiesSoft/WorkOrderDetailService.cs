using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesBilling;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppService.InterfaceSchedule;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class WorkOrderDetailService : IWorkOrderDetailService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IEnumMultilLanguageService _enumMultilLanguage;
    private readonly IScheduleSyncService _scheduleSync;
    private readonly IBillingService _billingService;

    public WorkOrderDetailService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IEnumMultilLanguageService enumMultilLanguage,
        IScheduleSyncService scheduleSync,
        IBillingService billingService)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _enumMultilLanguage = enumMultilLanguage;
        _scheduleSync = scheduleSync;
        _billingService = billingService;
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderDetail>>> GetAsync(
        Guid workOrderId,
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<WorkOrderDetail>>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            bool orderExists = await _context.WorkOrders.AnyAsync(item =>
                item.WorkOrderId == workOrderId
                && item.CorporationId == user.CorporationId);

            if (!orderExists)
            {
                return Fail<IEnumerable<WorkOrderDetail>>(
                    nameof(Resource.Generic_IdNotFound));
            }

            var query = _context.WorkOrderDetails
                .AsNoTracking()
                .Include(item => item.ServiceClient)
                .Include(item => item.Product)
                .Include(item => item.Technician)
                .Where(item =>
                    item.WorkOrderId == workOrderId
                    && item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.ServiceClient!.ServiceName.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var result = await query
                .OrderBy(item => item.ServiceClient!.ServiceName)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<WorkOrderDetail>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderDetail>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetail>> GetAsync(
        Guid id,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<WorkOrderDetail>(nameof(Resource.Generic_AuthIdFail));
            }

            var model = await _context.WorkOrderDetails
                .AsNoTracking()
                .Include(item => item.ServiceClient)
                .Include(item => item.Product)
                .Include(item => item.Technician)
                .Include(item => item.WorkOrder)
                    .ThenInclude(order => order!.Client)
                .Include(item => item.WorkOrder)
                    .ThenInclude(order => order!.Vehicle)
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderDetailId == id
                    && item.CorporationId == user.CorporationId);

            return model == null
                ? Fail<WorkOrderDetail>(nameof(Resource.Generic_IdNotFound))
                : Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrderDetail>(exception);
        }
    }

    //Todos los servicios de la orden con sus repuestos, listos para pintar
    public async Task<ActionResponse<WorkOrderBillDTO>> GetBillAsync(Guid workOrderId, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<WorkOrderBillDTO>(nameof(Resource.Generic_AuthIdFail));

            var order = await _context.WorkOrders
                .AsNoTracking()
                .Where(item => item.WorkOrderId == workOrderId && item.CorporationId == user.CorporationId)
                .Select(item => new { WorkshopName = item.Workshop!.Name })
                .FirstOrDefaultAsync();
            if (order == null) return Fail<WorkOrderBillDTO>(nameof(Resource.Generic_IdNotFound));

            var details = await _context.WorkOrderDetails
                .AsNoTracking()
                .Where(item => item.WorkOrderId == workOrderId && item.CorporationId == user.CorporationId)
                .OrderBy(item => item.ServiceClient!.ServiceName)
                .Select(item => new
                {
                    item.WorkOrderDetailId,
                    Name = item.ServiceClient!.ServiceName,
                    Technician = item.Technician!.FirstName + " " + item.Technician.LastName,
                    item.Status,
                    item.Quantity,
                    item.UnitPrice,
                    item.TaxRate,
                    item.ProductId,
                    ProductName = item.Product!.Name,
                    ProductStorageName = item.ProductStorage!.StorageName,
                    item.ProductQuantity,
                    item.ProductUnitPrice,
                    item.ProductTaxRate,
                    Photos = _context.WorkOrderDetailImages.Count(image => image.WorkOrderDetailId == item.WorkOrderDetailId)
                })
                .ToListAsync();

            var parts = await _context.WorkOrderDetailParts
                .AsNoTracking()
                .Where(part => part.WorkOrderId == workOrderId && part.CorporationId == user.CorporationId)
                .OrderBy(part => part.Product!.Name)
                .Select(part => new
                {
                    part.WorkOrderDetailPartId,
                    Name = part.Product!.Name,
                    part.ProductStorage!.StorageName,
                    part.Quantity,
                    part.UnitPrice,
                    part.TaxRate
                })
                .ToListAsync();

            WorkOrderBillDTO bill = new() { WorkshopName = order.WorkshopName };

            foreach (var detail in details)
            {
                BillServiceDTO service = new()
                {
                    WorkOrderDetailId = detail.WorkOrderDetailId,
                    Name = detail.Name,
                    Technician = detail.Technician.Trim(),
                    Status = detail.Status,
                    Quantity = detail.Quantity,
                    Price = detail.UnitPrice,
                    Tax = TaxOf(detail.Quantity, detail.UnitPrice, detail.TaxRate),
                    Photos = detail.Photos
                };
                service.Total = SubtotalOf(service.Quantity, service.Price) + service.Tax;

                //Producto que venia dentro del servicio: se muestra como linea, se cambia editando el servicio
                if (detail.ProductId.HasValue)
                {
                    bill.Parts.Add(BillPart(null, detail.ProductName, detail.ProductStorageName,
                        detail.ProductQuantity, detail.ProductUnitPrice, detail.ProductTaxRate));
                }

                bill.Services.Add(service);
            }

            bill.Parts.AddRange(parts.Select(part => BillPart(part.WorkOrderDetailPartId, part.Name,
                part.StorageName, part.Quantity, part.UnitPrice, part.TaxRate)));

            bill.Subtotal = bill.Services.Sum(item => SubtotalOf(item.Quantity, item.Price))
                + bill.Parts.Sum(item => SubtotalOf(item.Quantity, item.Price));
            bill.Tax = bill.Services.Sum(item => item.Tax) + bill.Parts.Sum(item => item.Tax);
            bill.Total = bill.Subtotal + bill.Tax;

            return Success(bill);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrderBillDTO>(exception);
        }
    }

    private static BillPartDTO BillPart(Guid? id, string name, string? storage, decimal quantity, decimal price, decimal taxRate)
    {
        decimal tax = TaxOf(quantity, price, taxRate);

        return new BillPartDTO
        {
            WorkOrderDetailPartId = id,
            Name = name,
            StorageName = storage ?? string.Empty,
            Quantity = quantity,
            Price = price,
            Tax = tax,
            Total = SubtotalOf(quantity, price) + tax
        };
    }

    private static decimal SubtotalOf(decimal quantity, decimal price) => decimal.Round(quantity * price, 2);

    private static decimal TaxOf(decimal quantity, decimal price, decimal rate) => decimal.Round(quantity * price * rate / 100, 2);

    public async Task<ActionResponse<WorkOrderDetailFormDataDTO>> GetFormDataAsync(
        string username,
        Guid? id = null)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<WorkOrderDetailFormDataDTO>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            int corporationId = user.CorporationId!.Value;
            WorkOrderDetail? current = id.HasValue
                ? await _context.WorkOrderDetails
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item =>
                        item.WorkOrderDetailId == id
                        && item.CorporationId == corporationId)
                : null;

            Guid currentServiceId = current?.ServiceClientId ?? Guid.Empty;
            Guid? currentProductId = current?.ProductId;
            Guid? currentProductStorageId = current?.ProductStorageId;
            Guid? currentTechnicianId = current?.TechnicianId;

            var services = await _context.ServiceClients
                .AsNoTracking()
                .Include(item => item.Tax)
                .Where(item =>
                    item.CorporationId == corporationId
                    && (item.Active || item.ServiceClientId == currentServiceId))
                .OrderBy(item => item.ServiceName)
                .ToListAsync();

            var products = await _context.Products
                .AsNoTracking()
                .Include(item => item.Tax)
                .Where(item =>
                    item.CorporationId == corporationId
                    && (item.Active || item.ProductId == currentProductId))
                .OrderBy(item => item.Name)
                .ToListAsync();

            var productStorages = await _context.ProductStorages
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == corporationId
                    && (item.Active || item.ProductStorageId == currentProductStorageId))
                .OrderBy(item => item.StorageName)
                .ToListAsync();

            var technicians = await _context.Technicians
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == corporationId
                    && (item.Active || item.TechnicianId == currentTechnicianId))
                .OrderBy(item => item.FirstName)
                .ThenBy(item => item.LastName)
                .Select(item => new GuidItemModel
                {
                    Value = item.TechnicianId,
                    Name = item.FirstName + " " + item.LastName
                })
                .ToListAsync();

            if (!id.HasValue)
            {
                services.Insert(0, new Tamx.Domain.EntitiesSoft.ServiceClient
                {
                    ServiceClientId = Guid.Empty,
                    ServiceName = _localizer[nameof(Resource.Select_Service)]
                });

                products.Insert(0, new Product
                {
                    ProductId = Guid.Empty,
                    Name = _localizer[nameof(Resource.Select_Product)]
                });

                productStorages.Insert(0, new ProductStorage
                {
                    ProductStorageId = Guid.Empty,
                    StorageName = "Seleccione una bodega"
                });

                technicians.Insert(0, new GuidItemModel
                {
                    Value = Guid.Empty,
                    Name = _localizer[nameof(Resource.Select_Technician)]
                });
            }

            return Success(new WorkOrderDetailFormDataDTO
            {
                Services = services,
                Products = products,
                ProductStorages = productStorages,
                Technicians = technicians
            });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrderDetailFormDataDTO>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetail>> AddAsync(
        WorkOrderDetail model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_AuthIdFail));
        }

        var order = await GetEditableOrderAsync(
            model.WorkOrderId,
            user.CorporationId!.Value);

        if (order == null)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_IdNotFound));
        }

        var validation = await PrepareAsync(model, user.CorporationId.Value);

        if (!validation.WasSuccess)
        {
            return validation;
        }

        model.WorkOrderDetailId = Guid.Empty;
        model.Status = WorkOrderDetailStatus.Pending;
        model.History =
        [
            CreateHistory(
                model,
                user,
                WorkOrderDetailStatus.Pending,
                _localizer[nameof(Resource.WorkOrderDetail_HistoryCreated)])
        ];

        try
        {
            await _transaction.BeginTransactionAsync();
            _context.WorkOrderDetails.Add(model);
            await _transaction.SaveChangesAsync();

            // Al agregar el ítem-Producto se descuenta del inventario de una vez.
            string? inventoryError = await ReduceStockForDetailAsync(model, user);

            if (inventoryError != null)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<WorkOrderDetail>
                {
                    WasSuccess = false,
                    Message = inventoryError
                };
            }

            await _scheduleSync.SyncWorkOrderDetailAsync(
                model.WorkOrderDetailId,
                user);
            await RecalculateOrderTotalAsync(order);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrderDetail>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<IntItemModel>>> GetStatusOptionsAsync(
        Guid id,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            WorkOrderDetail? detail = user == null
                ? null
                : await _context.WorkOrderDetails
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item =>
                        item.WorkOrderDetailId == id
                        && item.CorporationId == user.CorporationId);

            if (detail == null)
            {
                return Fail<IEnumerable<IntItemModel>>(
                    nameof(Resource.Generic_IdNotFound));
            }

            if (!await CanAccessDetailAsync(
                detail,
                username,
                user!.CorporationId!.Value))
            {
                return Fail<IEnumerable<IntItemModel>>(
                    nameof(Resource.HttpCode_UnauthorizedDeniedMsg));
            }

            var options = _enumMultilLanguage
                .GetEnumSelectList<WorkOrderDetailStatus>()
                .Where(item =>
                    (WorkOrderDetailStatus)item.Value == detail.Status
                    || IsValidStatusTransition(
                        detail.Status,
                        (WorkOrderDetailStatus)item.Value))
                .ToList();

            return Success<IEnumerable<IntItemModel>>(options);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<IntItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderDetailHistory>>> GetHistoryAsync(
        Guid id,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<WorkOrderDetailHistory>>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            bool detailExists = await _context.WorkOrderDetails.AnyAsync(item =>
                item.WorkOrderDetailId == id
                && item.CorporationId == user.CorporationId);

            if (!detailExists)
            {
                return Fail<IEnumerable<WorkOrderDetailHistory>>(
                    nameof(Resource.Generic_IdNotFound));
            }


            var detail = await _context.WorkOrderDetails
                .AsNoTracking()
                .FirstAsync(item =>
                    item.WorkOrderDetailId == id
                    && item.CorporationId == user.CorporationId);

            if (!await CanAccessDetailAsync(
                detail,
                username,
                user.CorporationId!.Value))
            {
                return Fail<IEnumerable<WorkOrderDetailHistory>>(
                    nameof(Resource.HttpCode_UnauthorizedDeniedMsg));
            }

            var history = await _context.WorkOrderDetailHistories
                .AsNoTracking()
                .Where(item =>
                    item.WorkOrderDetailId == id
                    && item.CorporationId == user.CorporationId)
                .OrderByDescending(item => item.DateCreated)
                .ToListAsync();

            return Success<IEnumerable<WorkOrderDetailHistory>>(history);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderDetailHistory>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<TechJobDTO>>> GetMyJobsAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<TechJobDTO>>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            var technician = await _context.Technicians
                .AsNoTracking()
                .FirstOrDefaultAsync(item =>
                    item.UserName == username
                    && item.CorporationId == user.CorporationId
                    && item.Active);

            if (technician == null)
            {
                return Fail<IEnumerable<TechJobDTO>>(
                    nameof(Resource.Generic_IdNotFound));
            }

            var query = _context.WorkOrderDetails
                .AsNoTracking()
                .Include(item => item.ServiceClient)
                .Include(item => item.Product)
                .Include(item => item.WorkOrder)
                    .ThenInclude(order => order!.Client)
                .Include(item => item.WorkOrder)
                    .ThenInclude(order => order!.Vehicle)
                .Where(item =>
                    item.TechnicianId == technician.TechnicianId
                    && item.CorporationId == user.CorporationId
                    && item.Status != WorkOrderDetailStatus.Done
                    && item.WorkOrder!.Status != WorkOrderStatus.Done
                    && item.WorkOrder.Status != WorkOrderStatus.Cancelled);

            //Totales por estado para las tarjetas de la pantalla
            var headers = _httpContextAccessor.HttpContext!.Response.Headers;
            headers["PendingCount"] = (await query.CountAsync(item => item.Status == WorkOrderDetailStatus.Pending)).ToString();
            headers["InProgressCount"] = (await query.CountAsync(item => item.Status == WorkOrderDetailStatus.InProgress)).ToString();

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.ServiceClient!.ServiceName.Contains(filter)
                    || item.WorkOrder!.WorkOrderNumber.ToString().Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var jobs = await query
                .OrderBy(item => item.WorkOrder!.DueDate)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<TechJobDTO>>(jobs.Select(TechJobMapper.ToDto).ToList());
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<TechJobDTO>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<JobHistoryDTO>>> GetJobHistoryAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<JobHistoryDTO>>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            Guid? loggedTechnicianId = await _context.Technicians
                .Where(item =>
                    item.UserName == username
                    && item.CorporationId == user.CorporationId)
                .Select(item => (Guid?)item.TechnicianId)
                .FirstOrDefaultAsync();

            if (!loggedTechnicianId.HasValue && await IsTechnicianAsync(user))
            {
                return Fail<IEnumerable<JobHistoryDTO>>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.WorkOrderDetails
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.Status == WorkOrderDetailStatus.Done);

            if (loggedTechnicianId.HasValue)
            {
                query = query.Where(item =>
                    item.TechnicianId == loggedTechnicianId.Value);
            }
            else if (pagination.GuidId.HasValue
                && pagination.GuidId.Value != Guid.Empty)
            {
                query = query.Where(item =>
                    item.TechnicianId == pagination.GuidId.Value);
            }

            if (DateTime.TryParse(pagination.DateStart, out DateTime dateStart))
            {
                DateTime startUtc = dateStart.Date;
                query = query.Where(item => item.History!.Any(history =>
                    history.Status == WorkOrderDetailStatus.Done
                    && history.DateCreated >= startUtc));
            }

            if (DateTime.TryParse(pagination.DateEnd, out DateTime dateEnd))
            {
                DateTime endUtc = dateEnd.Date.AddDays(1);
                query = query.Where(item => item.History!.Any(history =>
                    history.Status == WorkOrderDetailStatus.Done
                    && history.DateCreated < endUtc));
            }

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.WorkOrder!.WorkOrderNumber.ToString().Contains(filter)
                    || item.ServiceClient!.ServiceName.Contains(filter)
                    || item.WorkOrder.Client!.BusinessName!.Contains(filter)
                    || item.WorkOrder.Client.FirstName.Contains(filter)
                    || item.WorkOrder.Client.LastName.Contains(filter)
                    || item.Technician!.FirstName.Contains(filter)
                    || item.Technician.LastName.Contains(filter)
                    || item.WorkOrder.VehiclePlate!.Contains(filter)
                    || item.WorkOrder.Vehicle!.Plate.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var jobs = await query
                .OrderByDescending(item => item.History!
                    .Where(history =>
                        history.Status == WorkOrderDetailStatus.Done)
                    .Max(history => history.DateCreated))
                .Paginate(pagination)
                .Select(item => new JobHistoryDTO
                {
                    WorkOrderDetailId = item.WorkOrderDetailId,
                    WorkOrderNumber = item.WorkOrder!.WorkOrderNumber,
                    Plate = item.WorkOrder.VehiclePlate ?? item.WorkOrder.Vehicle!.Plate,
                    ClientName = item.WorkOrder.Client!.BusinessName == null || item.WorkOrder.Client.BusinessName == ""
                        ? item.WorkOrder.Client.FirstName + " " + item.WorkOrder.Client.LastName
                        : item.WorkOrder.Client.BusinessName,
                    VehicleName = item.WorkOrder.Vehicle!.Brand + " " + item.WorkOrder.Vehicle.Model,
                    ServiceName = item.ServiceClient!.ServiceName,
                    TechnicianName = item.Technician!.FirstName + " " + item.Technician.LastName,
                    CompletedDate = item.History!
                        .Where(history => history.Status == WorkOrderDetailStatus.Done)
                        .Max(history => (DateTime?)history.DateCreated)
                })
                .ToListAsync();

            return Success<IEnumerable<JobHistoryDTO>>(jobs);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<JobHistoryDTO>>(
                exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetail>> UpdateAsync(
        WorkOrderDetail model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_AuthIdFail));
        }

        var current = await _context.WorkOrderDetails
            .FirstOrDefaultAsync(item =>
                item.WorkOrderDetailId == model.WorkOrderDetailId
                && item.CorporationId == user.CorporationId);

        if (current == null)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_IdNotFound));
        }

        var order = await GetEditableOrderAsync(
            current.WorkOrderId,
            user.CorporationId!.Value);

        if (order == null)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_InvalidModel));
        }

        model.WorkOrderId = current.WorkOrderId;
        var validation = await PrepareAsync(model, user.CorporationId.Value);

        if (!validation.WasSuccess)
        {
            return validation;
        }

        Guid? previousProductId = current.ProductId;
        Guid? previousStorageId = current.ProductStorageId;
        decimal previousProductQuantity = current.ProductQuantity;

        current.ServiceClientId = model.ServiceClientId;
        current.ProductId = model.ProductId;
        current.ProductStorageId = model.ProductStorageId;
        current.TechnicianId = model.TechnicianId;
        current.Quantity = model.Quantity;
        current.ProductQuantity = model.ProductQuantity;
        current.UnitPrice = model.UnitPrice;
        current.TaxRate = model.TaxRate;
        current.ProductUnitPrice = model.ProductUnitPrice;
        current.ProductTaxRate = model.ProductTaxRate;
        current.Instructions = model.Instructions;

        bool productChanged = previousProductId != current.ProductId
            || previousStorageId != current.ProductStorageId
            || previousProductQuantity != current.ProductQuantity;

        try
        {
            await _transaction.BeginTransactionAsync();

            if (productChanged)
            {
                // Se revierte el consumo anterior y se aplica el nuevo, para que
                // editar la línea mantenga el inventario coherente.
                await RestoreStockForDetailAsync(current, user);
                await _transaction.SaveChangesAsync();

                string? inventoryError = await ReduceStockForDetailAsync(current, user);

                if (inventoryError != null)
                {
                    await _transaction.RollbackTransactionAsync();
                    return new ActionResponse<WorkOrderDetail>
                    {
                        WasSuccess = false,
                        Message = inventoryError
                    };
                }
            }

            await _transaction.SaveChangesAsync();
            await _scheduleSync.SyncWorkOrderDetailAsync(
                current.WorkOrderDetailId,
                user);
            await RecalculateOrderTotalAsync(order);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrderDetail>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        User? user = await GetCorporateUserAsync(username);
        var model = user == null
            ? null
            : await _context.WorkOrderDetails.FirstOrDefaultAsync(item =>
                item.WorkOrderDetailId == id
                && item.CorporationId == user.CorporationId);

        if (model == null || user == null)
        {
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));
        }

        var order = await GetEditableOrderAsync(
            model.WorkOrderId,
            user.CorporationId!.Value);

        if (order == null)
        {
            return Fail<bool>(nameof(Resource.Generic_InvalidModel));
        }

        try
        {
            await _transaction.BeginTransactionAsync();

            // Al quitar el ítem-Producto se restituye lo consumido al inventario.
            await RestoreStockForDetailAsync(model, user);

            _context.WorkOrderDetails.Remove(model);
            await _transaction.SaveChangesAsync();
            await RecalculateOrderTotalAsync(order);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetail>> ChangeStatusAsync(
        WorkOrderDetailStatusUpdateDTO model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);
        WorkOrderDetail? detail = user == null
            ? null
            : await _context.WorkOrderDetails
                .Include(item => item.WorkOrder)
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderDetailId == model.WorkOrderDetailId
                    && item.CorporationId == user.CorporationId);

        if (detail == null || user == null || detail.WorkOrder == null)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_IdNotFound));
        }

        if (string.IsNullOrWhiteSpace(model.Comment))
        {
            return Fail<WorkOrderDetail>("Status_CommentRequired");
        }

        if (detail.WorkOrder.Status is WorkOrderStatus.Done or WorkOrderStatus.Cancelled)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_InvalidModel));
        }

        var technician = await _context.Technicians
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.UserName == username
                && item.CorporationId == user.CorporationId);

        if (technician == null
            ? await IsTechnicianAsync(user)
            : detail.TechnicianId != technician.TechnicianId)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.HttpCode_UnauthorizedDeniedMsg));
        }

        if (detail.Status != model.Status
            && !IsValidStatusTransition(detail.Status, model.Status))
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_InvalidModel));
        }

        detail.Status = model.Status;
        _context.WorkOrderDetailHistories.Add(
            CreateHistory(
                detail,
                user,
                model.Status,
                model.Comment.Trim()));

        try
        {
            await _transaction.BeginTransactionAsync();

            await _transaction.SaveChangesAsync();
            ActionResponse<bool> synchronizationResponse =
                await SynchronizeWorkOrderStatusAsync(detail.WorkOrder, user);

            if (!synchronizationResponse.WasSuccess)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<WorkOrderDetail>
                {
                    WasSuccess = false,
                    Message = synchronizationResponse.Message
                };
            }

            await _scheduleSync.SyncWorkOrderDetailAsync(
                detail.WorkOrderDetailId,
                user);
            await _scheduleSync.SyncWorkOrderAsync(
                detail.WorkOrder.WorkOrderId,
                user);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            //La respuesta lleva solo lo cambiado: ni precios ni datos de la orden
            return Success(new WorkOrderDetail
            {
                WorkOrderDetailId = detail.WorkOrderDetailId,
                Status = detail.Status
            });
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrderDetail>(exception);
        }
    }

    private async Task<ActionResponse<WorkOrderDetail>> PrepareAsync(
        WorkOrderDetail model,
        int corporationId)
    {
        Guid currentServiceId = model.WorkOrderDetailId == Guid.Empty
            ? Guid.Empty
            : await _context.WorkOrderDetails
                .Where(item =>
                    item.WorkOrderDetailId == model.WorkOrderDetailId
                    && item.CorporationId == corporationId)
                .Select(item => item.ServiceClientId)
                .FirstOrDefaultAsync();

        Guid currentProductId = model.WorkOrderDetailId == Guid.Empty
            ? Guid.Empty
            : await _context.WorkOrderDetails
                .Where(item =>
                    item.WorkOrderDetailId == model.WorkOrderDetailId
                    && item.CorporationId == corporationId)
                .Select(item => item.ProductId)
                .FirstOrDefaultAsync() ?? Guid.Empty;

        var service = await _context.ServiceClients
            .Include(item => item.Tax)
            .FirstOrDefaultAsync(item =>
                item.ServiceClientId == model.ServiceClientId
                && item.CorporationId == corporationId
                && (item.Active || item.ServiceClientId == currentServiceId));

        if (service == null || model.Quantity <= 0)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_InvalidModel));
        }

        Product? product = null;

        if (model.ProductId.HasValue)
        {
            product = await _context.Products
                .Include(item => item.Tax)
                .FirstOrDefaultAsync(item =>
                    item.ProductId == model.ProductId
                    && item.CorporationId == corporationId
                    && (item.Active || item.ProductId == currentProductId));
        }

        // Los repuestos se registran como líneas independientes del servicio.
        // El indicador del servicio orienta al usuario, pero no limita el detalle a uno.
        bool productIsValid = true;

        if (model.ProductId.HasValue)
        {
            productIsValid = productIsValid
                && model.ProductStorageId.HasValue
                && model.ProductQuantity > 0
                && await _context.ProductStorages.AnyAsync(item =>
                    item.ProductStorageId == model.ProductStorageId
                    && item.CorporationId == corporationId
                    && item.Active);
        }

        bool technicianIsValid = !model.TechnicianId.HasValue
            || await _context.Technicians.AnyAsync(item =>
                item.TechnicianId == model.TechnicianId
                && item.CorporationId == corporationId
                && item.Active);

        if (!productIsValid
            || !technicianIsValid)
        {
            return Fail<WorkOrderDetail>(nameof(Resource.Generic_InvalidModel));
        }

        model.CorporationId = corporationId;
        model.UnitPrice = service.Price;
        model.TaxRate = service.Tax?.Rate ?? 0;
        model.ProductUnitPrice = product?.Price ?? 0;
        model.ProductTaxRate = product?.Tax?.Rate ?? 0;

        return Success(model);
    }

    private Task<WorkOrder?> GetEditableOrderAsync(Guid id, int corporationId)
    {
        return _context.WorkOrders.FirstOrDefaultAsync(item =>
            item.WorkOrderId == id
            && item.CorporationId == corporationId
            && item.Status != WorkOrderStatus.Done
            && item.Status != WorkOrderStatus.Cancelled);
    }

    private async Task RecalculateOrderTotalAsync(WorkOrder order)
    {
        decimal detailsTotal = await _context.WorkOrderDetails
            .Where(item => item.WorkOrderId == order.WorkOrderId)
            .SumAsync(item =>
                item.Quantity
                * item.UnitPrice
                * (1 + item.TaxRate / 100)
                + (item.ProductId.HasValue
                    ? item.ProductQuantity
                      * item.ProductUnitPrice
                      * (1 + item.ProductTaxRate / 100)
                    : 0));

        decimal partsTotal = await _context.WorkOrderDetailParts
            .Where(item => item.WorkOrderId == order.WorkOrderId)
            .SumAsync(item => item.Quantity * item.UnitPrice * (1 + item.TaxRate / 100));

        order.Total = decimal.Round(detailsTotal + partsTotal, 2);
    }

    // Descuenta del inventario la cantidad del ítem-Producto y registra el movimiento.
    // Se invoca al AGREGAR la línea (o al re-aplicar tras una edición).
    private async Task<string?> ReduceStockForDetailAsync(WorkOrderDetail detail, User user)
    {
        if (!detail.ProductId.HasValue)
        {
            return null;
        }

        if (!detail.ProductStorageId.HasValue || detail.ProductQuantity <= 0)
        {
            return "El repuesto debe tener una bodega y una cantidad válida.";
        }

        var stock = await _context.ProductStocks.FirstOrDefaultAsync(item =>
            item.CorporationId == user.CorporationId
            && item.ProductId == detail.ProductId.Value
            && item.ProductStorageId == detail.ProductStorageId.Value);

        if (stock == null)
        {
            return "El repuesto no tiene inventario disponible en la bodega seleccionada.";
        }

        decimal stockBefore = stock.Stock;

        if (stockBefore < detail.ProductQuantity)
        {
            return $"Inventario insuficiente. Disponible: {stockBefore:N2}; requerido: {detail.ProductQuantity:N2}.";
        }

        stock.ReduceStock(detail.ProductQuantity);

        _context.InventoryMovements.Add(new InventoryMovement
        {
            MovementType = InventoryMovementType.WorkOrderConsumption,
            ProductId = detail.ProductId.Value,
            ProductStorageId = detail.ProductStorageId.Value,
            WorkOrderId = detail.WorkOrderId,
            WorkOrderDetailId = detail.WorkOrderDetailId,
            Quantity = -detail.ProductQuantity,
            StockBefore = stockBefore,
            StockAfter = stock.Stock,
            Reason = "Consumo por ítem de orden de trabajo.",
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        });

        return null;
    }

    // Restituye al inventario lo consumido por el ítem y elimina sus movimientos de consumo.
    // Se invoca al QUITAR la línea (o antes de re-aplicar tras una edición).
    private async Task RestoreStockForDetailAsync(WorkOrderDetail detail, User user)
    {
        var movements = await _context.InventoryMovements
            .Where(item =>
                item.CorporationId == user.CorporationId
                && item.WorkOrderDetailId == detail.WorkOrderDetailId
                && !item.WorkOrderDetailPartId.HasValue
                && item.MovementType == InventoryMovementType.WorkOrderConsumption)
            .ToListAsync();

        foreach (var movement in movements)
        {
            var stock = await _context.ProductStocks.FirstOrDefaultAsync(item =>
                item.CorporationId == user.CorporationId
                && item.ProductId == movement.ProductId
                && item.ProductStorageId == movement.ProductStorageId);

            stock?.AddStock(Math.Abs(movement.Quantity));
        }

        _context.InventoryMovements.RemoveRange(movements);
    }

    private async Task<ActionResponse<bool>> SynchronizeWorkOrderStatusAsync(
        WorkOrder order,
        User user)
    {
        if (order.Status is
            WorkOrderStatus.Done or
            WorkOrderStatus.Cancelled)
        {
            return Success(true);
        }

        var statuses = await _context.WorkOrderDetails
            .Where(item => item.WorkOrderId == order.WorkOrderId)
            .Select(item => item.Status)
            .ToListAsync();

        //La orden queda abierta aunque todo este terminado; la cierra el usuario
        bool started = statuses.Any(status => status != WorkOrderDetailStatus.Pending);
        WorkOrderStatus nextStatus = started ? WorkOrderStatus.InProgress : WorkOrderStatus.Draft;
        string comment = _localizer[started
            ? nameof(Resource.WorkOrder_AutoInProgress)
            : nameof(Resource.WorkOrder_AutoValidation)];

        if (order.Status == nextStatus)
        {
            return Success(true);
        }

        order.Status = nextStatus;
        _context.WorkOrderHistories.Add(new WorkOrderHistory
        {
            WorkOrderId = order.WorkOrderId,
            Status = nextStatus,
            Comment = comment,
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        });

        return Success(true);
    }

    private static bool IsValidStatusTransition(
        WorkOrderDetailStatus current,
        WorkOrderDetailStatus next)
    {
        return current switch
        {
            WorkOrderDetailStatus.Pending => next is
                WorkOrderDetailStatus.InProgress,
            WorkOrderDetailStatus.InProgress => next is
                WorkOrderDetailStatus.Done,
            WorkOrderDetailStatus.Testing => next is
                WorkOrderDetailStatus.Done or
                WorkOrderDetailStatus.InProgress,
            WorkOrderDetailStatus.Done => next is
                WorkOrderDetailStatus.InProgress,
            _ => false
        };
    }

    private static WorkOrderDetailHistory CreateHistory(
        WorkOrderDetail detail,
        User user,
        WorkOrderDetailStatus status,
        string? comment)
    {
        return new WorkOrderDetailHistory
        {
            WorkOrderDetailId = detail.WorkOrderDetailId,
            Status = status,
            Comment = comment,
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        };
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private async Task<bool> CanAccessDetailAsync(
        WorkOrderDetail detail,
        string username,
        int corporationId)
    {
        var technician = await _context.Technicians
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.UserName == username
                && item.CorporationId == corporationId);

        if (technician != null) return detail.TechnicianId == technician.TechnicianId;

        return !await _context.UserRoleDetails.AnyAsync(role =>
            role.User!.UserName == username
            && role.UserType == UserType.Technician);
    }

    private Task<bool> IsTechnicianAsync(User user)
    {
        return _context.UserRoleDetails.AnyAsync(role =>
            role.UserId == user.Id
            && role.UserType == UserType.Technician);
    }

    private ActionResponse<T> Fail<T>(string resource)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[resource]
        };
    }

    private static ActionResponse<T> Success<T>(T result)
    {
        return new ActionResponse<T>
        {
            WasSuccess = true,
            Result = result
        };
    }
}
