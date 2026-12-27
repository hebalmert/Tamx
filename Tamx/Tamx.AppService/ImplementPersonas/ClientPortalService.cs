using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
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

    public ClientPortalService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IUserHelper users,
        IFileStorage files,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IOptions<ImgSetting> images)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _files = files;
        _errors = errors;
        _localizer = localizer;
        _images = images.Value;
    }

    public async Task<ActionResponse<IEnumerable<CxCBill>>> GetBillsAsync(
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
                return Fail<IEnumerable<CxCBill>>(nameof(Resource.Generic_AuthIdFail));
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

            return Success<IEnumerable<CxCBill>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<CxCBill>>(exception);
        }
    }

    public async Task<ActionResponse<CxCBill>> GetBillAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<CxCBill>(nameof(Resource.Generic_AuthIdFail));
            }

            CxCBill? bill = await _context.CxCBills
                .AsNoTracking()
                .Include(item => item.CxCBillDetails)
                .FirstOrDefaultAsync(item =>
                    item.CxCBillId == id
                    && item.CorporationId == user!.CorporationId
                    && item.ClientId == clientId.Value);

            return bill == null
                ? Fail<CxCBill>(nameof(Resource.Generic_IdNotFound))
                : Success(bill);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<CxCBill>(exception);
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

    public async Task<ActionResponse<IEnumerable<WorkOrder>>> GetWorkOrdersAsync(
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
                return Fail<IEnumerable<WorkOrder>>(nameof(Resource.Generic_AuthIdFail));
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

            return Success<IEnumerable<WorkOrder>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrder>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrder>> GetWorkOrderAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? clientId = user == null
                ? null
                : await GetClientIdAsync(user);

            if (!clientId.HasValue)
            {
                return Fail<WorkOrder>(nameof(Resource.Generic_AuthIdFail));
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
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderId == id
                    && item.CorporationId == user!.CorporationId
                    && item.ClientId == clientId.Value);

            if (workOrder == null)
            {
                return Fail<WorkOrder>(nameof(Resource.Generic_IdNotFound));
            }

            // Tiempo estimado de terminado = suma de horas estimadas de los servicios de la orden.
            workOrder.TotalEstimatedHours = workOrder.Details?
                .Sum(detail => detail.ServiceClient?.EstimatedHours ?? 0) ?? 0;

            return Success(workOrder);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrder>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetDetailImagesAsync(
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
                return Fail<IEnumerable<WorkOrderDetailImage>>(nameof(Resource.Generic_AuthIdFail));
            }

            bool owned = await _context.WorkOrderDetails
                .AsNoTracking()
                .AnyAsync(item =>
                    item.WorkOrderDetailId == workOrderDetailId
                    && item.CorporationId == user!.CorporationId
                    && item.WorkOrder!.ClientId == clientId.Value);

            if (!owned)
            {
                return Fail<IEnumerable<WorkOrderDetailImage>>(nameof(Resource.Generic_IdNotFound));
            }

            List<WorkOrderDetailImage> images = await _context.WorkOrderDetailImages
                .AsNoTracking()
                .Where(item =>
                    item.WorkOrderDetailId == workOrderDetailId
                    && item.ImageType == imageType
                    && item.CorporationId == user!.CorporationId)
                .OrderBy(item => item.DateCreated)
                .ToListAsync();

            foreach (WorkOrderDetailImage image in images)
            {
                image.ImageFullPath = await GetImageUrlAsync(image.Imagen, imageType);
            }

            return Success<IEnumerable<WorkOrderDetailImage>>(images);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderDetailImage>>(exception);
        }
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
