using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
using Tamx.AppService.InterfacesPayment;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementPersonas;

public class ClientPortalService : IClientPortalService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserHelper _users;
    private readonly IFileStorage _files;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly ImgSetting _images;
    private readonly ICxCTicketService _tickets;

    public ClientPortalService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IUserHelper users,
        IFileStorage files,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IOptions<ImgSetting> images,
        ICxCTicketService tickets)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _files = files;
        _errors = errors;
        _localizer = localizer;
        _images = images.Value;
        _tickets = tickets;
    }

    public async Task<ActionResponse<IEnumerable<PortalBillDTO>>> GetBillsAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<IEnumerable<PortalBillDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.CxCBills
                .AsNoTracking()
                .Include(item => item.CxCBillDetails)
                .Include(item => item.Sell)
                .Where(item =>
                    item.CorporationId == user!.CorporationId
                    && item.ClientId == clientId.Value);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.CollectionNumber!.Contains(filter)
                    || item.Description.Contains(filter)
                    || item.Sell!.VehicleName.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<CxCBill> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            // Se expone el vehiculo (desde el Sell) para que el cliente agrupe las cuentas por vehiculo.
            foreach (CxCBill bill in result)
            {
                bill.VehicleName = bill.Sell?.VehicleName;
                bill.Sell = null;
            }

            return Success<IEnumerable<PortalBillDTO>>(result.Select(bill => ToDto(bill)).ToList());
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PortalBillDTO>>(exception);
        }
    }

    public async Task<ActionResponse<PortalBillDTO>> GetBillAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<PortalBillDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            CxCBill? bill = await _context.CxCBills
                .AsNoTracking()
                .Include(item => item.CxCBillDetails)
                .FirstOrDefaultAsync(item =>
                    item.CxCBillId == id
                    && item.CorporationId == user!.CorporationId
                    && item.ClientId == clientId.Value);

            return bill == null
                ? Fail<PortalBillDTO>(nameof(Resource.Generic_IdNotFound))
                : Success(ToDto(bill));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PortalBillDTO>(exception);
        }
    }

    public async Task<ActionResponse<ClientPortalSummaryDTO>> GetSummaryAsync(string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<ClientPortalSummaryDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            int corporationId = user!.CorporationId!.Value;
            Guid currentClientId = clientId.Value;

            var bills = _context.CxCBills
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == corporationId
                    && item.ClientId == currentClientId
                    && !item.Cancelled);

            var summary = new ClientPortalSummaryDTO
            {
                TotalBilled = await bills.SumAsync(item => (decimal?)item.Total) ?? 0,
                PendingBalance = await bills.SumAsync(item => (decimal?)item.Balance) ?? 0,
                PendingBills = await bills.CountAsync(item => !item.Paid),
                WorkOrdersCount = await _context.WorkOrders.CountAsync(item =>
                    item.CorporationId == corporationId
                    && item.ClientId == currentClientId)
            };

            var orders = _context.WorkOrders.Where(item =>
                item.CorporationId == corporationId
                && item.ClientId == currentClientId);

            summary.FinishedCount = await orders.CountAsync(item => item.Status == WorkOrderStatus.Done);
            summary.InWorkshopCount = await orders.CountAsync(item =>
                item.Status != WorkOrderStatus.Done
                && item.Status != WorkOrderStatus.Cancelled);

            summary.TotalPaid = await _context.CxCBillDetails
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == corporationId
                    && item.CxCBill!.ClientId == currentClientId
                    && !item.CxCBill.Cancelled)
                .SumAsync(item => (decimal?)item.PaymentAmount) ?? 0;

            return Success(summary);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ClientPortalSummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<PortalOrderDTO>>> GetWorkOrdersAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<IEnumerable<PortalOrderDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.WorkOrders
                .AsNoTracking()
                .Include(item => item.Vehicle)
                .Where(item =>
                    item.CorporationId == user!.CorporationId
                    && item.ClientId == clientId.Value);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.WorkOrderNumber.ToString().Contains(filter)
                    || item.VehiclePlate!.Contains(filter)
                    || item.Vehicle!.Plate.Contains(filter)
                    || item.Vehicle.Brand.Contains(filter)
                    || item.Vehicle.Model.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<WorkOrder> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<PortalOrderDTO>>(result
                .Select(order => new PortalOrderDTO
                {
                    WorkOrderId = order.WorkOrderId,
                    WorkOrderNumber = order.WorkOrderNumber,
                    DateCreated = order.DateCreated,
                    DueDate = order.DueDate,
                    Status = order.Status,
                    Plate = order.VehiclePlate ?? order.Vehicle?.Plate ?? string.Empty,
                    Vehicle = $"{order.Vehicle?.Brand} {order.Vehicle?.Model}".Trim(),
                    Total = order.Total
                })
                .ToList());
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PortalOrderDTO>>(exception);
        }
    }

    public async Task<ActionResponse<PortalOrderDetailDTO>> GetWorkOrderAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<PortalOrderDetailDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            WorkOrder? workOrder = await _context.WorkOrders
                .AsNoTracking()
                .Include(item => item.Vehicle)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.ServiceClient)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.Product)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.History)
                .Include(item => item.Parts!)
                    .ThenInclude(item => item.Product)
                .AsSplitQuery()
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderId == id
                    && item.CorporationId == user!.CorporationId
                    && item.ClientId == clientId.Value);

            if (workOrder == null)
            {
                return Fail<PortalOrderDetailDTO>(nameof(Resource.Generic_IdNotFound));
            }

            return Success(ToDto(workOrder));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PortalOrderDetailDTO>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<PortalImageDTO>>> GetDetailImagesAsync(
        Guid workOrderDetailId,
        WorkOrderImageType imageType,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<IEnumerable<PortalImageDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            bool owned = await _context.WorkOrderDetails
                .AsNoTracking()
                .AnyAsync(item =>
                    item.WorkOrderDetailId == workOrderDetailId
                    && item.CorporationId == user!.CorporationId
                    && item.WorkOrder!.ClientId == clientId.Value);

            if (!owned)
            {
                return Fail<IEnumerable<PortalImageDTO>>(nameof(Resource.Generic_IdNotFound));
            }

            List<WorkOrderDetailImage> images = await _context.WorkOrderDetailImages
                .AsNoTracking()
                .Where(item =>
                    item.WorkOrderDetailId == workOrderDetailId
                    && item.ImageType == imageType
                    && item.CorporationId == user!.CorporationId)
                .OrderBy(item => item.DateCreated)
                .ToListAsync();

            var result = new List<PortalImageDTO>();

            foreach (WorkOrderDetailImage image in images)
            {
                result.Add(new PortalImageDTO
                {
                    WorkOrderDetailImageId = image.WorkOrderDetailImageId,
                    ImageType = image.ImageType,
                    ImageFullPath = await GetImageUrlAsync(image.Imagen, imageType)
                });
            }

            return Success<IEnumerable<PortalImageDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PortalImageDTO>>(exception);
        }
    }

    public async Task<ActionResponse<byte[]>> GetTicketAsync(Guid id, Guid? paymentId, int offsetMinutes, string username)
    {
        //Primero se confirma que la cuenta es de este cliente
        ActionResponse<PortalBillDTO> bill = await GetBillAsync(id, username);
        if (!bill.WasSuccess)
        {
            return new ActionResponse<byte[]> { WasSuccess = false, Message = bill.Message };
        }

        return await _tickets.GetAsync(id, paymentId, offsetMinutes, username);
    }

    // Al cliente solo le viaja lo que puede ver: nada de costos, ganancias ni usuarios internos.
    private static PortalBillDTO ToDto(CxCBill bill)
    {
        //El vehiculo llega como "PLACA - Marca Modelo"
        string[] vehicle = (bill.VehicleName ?? string.Empty).Split(" - ", 2);
        bool hasPlate = vehicle.Length == 2;

        return new PortalBillDTO
        {
            CxCBillId = bill.CxCBillId,
            DateCreated = bill.DateCreated,
            CollectionNumber = bill.CollectionNumber,
            Description = bill.Description,
            ClientName = bill.ClientName,
            Plate = hasPlate ? vehicle[0] : null,
            VehicleName = hasPlate ? vehicle[1] : bill.VehicleName,
            Total = bill.Total,
            Balance = bill.Balance,
            Paid = bill.Paid,
            Cancelled = bill.Cancelled,
            CxCBillDetails = (bill.CxCBillDetails ?? [])
                .Select(payment => new PortalBillPaymentDTO
                {
                    CxCBillDetailId = payment.CxCBillDetailId,
                    DateCreated = payment.DateCreated,
                    PaymentMethod = payment.PaymentMethod,
                    Reference = payment.Reference,
                    Comment = payment.Comment,
                    PreviousBalance = payment.PreviousBalance,
                    PaymentAmount = payment.PaymentAmount,
                    DiscountAmount = payment.DiscountAmount,
                    RemainingBalance = payment.RemainingBalance
                })
                .ToList()
        };
    }

    private static PortalOrderDetailDTO ToDto(WorkOrder order)
    {
        var lines = new List<PortalOrderLineDTO>();

        foreach (var detail in order.Details ?? [])
        {
            lines.Add(new PortalOrderLineDTO
            {
                WorkOrderDetailId = detail.WorkOrderDetailId,
                Name = detail.ServiceClient?.ServiceName ?? string.Empty,
                Quantity = detail.Quantity,
                UnitPrice = detail.UnitPrice,
                TaxRate = detail.TaxRate,
                Status = detail.Status
            });

            if (detail.Product != null)
            {
                lines.Add(new PortalOrderLineDTO
                {
                    Name = detail.Product.Name,
                    IsPart = true,
                    Quantity = detail.ProductQuantity,
                    UnitPrice = detail.ProductUnitPrice,
                    TaxRate = detail.ProductTaxRate
                });
            }
        }

        foreach (var part in order.Parts ?? [])
        {
            lines.Add(new PortalOrderLineDTO
            {
                Name = part.Product?.Name ?? string.Empty,
                IsPart = true,
                Quantity = part.Quantity,
                UnitPrice = part.UnitPrice,
                TaxRate = part.TaxRate
            });
        }

        decimal subTotal = decimal.Round(lines.Sum(line => line.Quantity * line.UnitPrice), 2);

        return new PortalOrderDetailDTO
        {
            WorkOrderId = order.WorkOrderId,
            WorkOrderNumber = order.WorkOrderNumber,
            DateCreated = order.DateCreated,
            DueDate = order.DueDate,
            Status = order.Status,
            Plate = order.VehiclePlate ?? order.Vehicle?.Plate ?? string.Empty,
            Vehicle = $"{order.Vehicle?.Brand} {order.Vehicle?.Model}".Trim(),
            TotalEstimatedHours = order.Details?.Sum(detail => detail.ServiceClient?.EstimatedHours ?? 0) ?? 0,
            SubTotal = subTotal,
            Tax = order.Total - subTotal,
            Total = order.Total,
            Lines = lines,
            Steps = (order.Details ?? [])
                .SelectMany(detail => (detail.History ?? [])
                    .Select(history => new PortalOrderStepDTO
                    {
                        DateCreated = history.DateCreated,
                        ServiceName = detail.ServiceClient?.ServiceName ?? string.Empty,
                        Status = history.Status
                    }))
                .OrderBy(step => step.DateCreated)
                .ToList()
        };
    }

    private string ContainerFor(WorkOrderImageType imageType)
    {
        // Before -> ImgDamages, After -> ImgSpareParts (mismos contenedores que el servicio de imagenes).
        return imageType == WorkOrderImageType.Before
            ? _images.ImgDamages
            : _images.ImgSpareParts;
    }

    private async Task<string> GetImageUrlAsync(string? name, WorkOrderImageType imageType)
    {
        return string.IsNullOrWhiteSpace(name)
            ? _images.ImgNoImage
            : await _files.GetBlobSasUrlAsync(name, ContainerFor(imageType), TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private async Task<Guid?> GetClientIdAsync(User user)
    {
        return await _context.Clients
            .AsNoTracking()
            .Where(item =>
                item.CorporationId == user.CorporationId
                && item.Active
                && item.UserName == user.UserName)
            .Select(item => (Guid?)item.ClientId)
            .FirstOrDefaultAsync();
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
