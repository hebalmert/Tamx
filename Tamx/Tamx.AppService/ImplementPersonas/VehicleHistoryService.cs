using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementPersonas;

public class VehicleHistoryService : IVehicleHistoryService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public VehicleHistoryService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    //Buscador por placa, VIN o dueno
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string? filter, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            string text = filter?.Trim() ?? string.Empty;

            List<GuidItemModel> result = await _context.Vehicles
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId
                    && (item.Plate.Contains(text)
                        || item.Vin!.Contains(text)
                        || item.Client!.FirstName.Contains(text)
                        || item.Client.LastName.Contains(text)
                        || item.Client.BusinessName!.Contains(text)))
                .OrderBy(item => item.Plate)
                .Take(20)
                .Select(item => new GuidItemModel
                {
                    Value = item.VehicleId,
                    Name = item.Plate + " - " + item.Brand + " " + item.Model + " - " + item.Client!.FirstName + " " + item.Client.LastName
                })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<VehicleHistoryDTO>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<VehicleHistoryDTO>(nameof(Resource.Generic_AuthIdFail));

            VehicleHistoryDTO? history = await _context.Vehicles
                .AsNoTracking()
                .Where(item => item.VehicleId == vehicleId && item.CorporationId == user.CorporationId)
                .Select(item => new VehicleHistoryDTO
                {
                    VehicleId = item.VehicleId,
                    Plate = item.Plate,
                    Brand = item.Brand,
                    Model = item.Model,
                    Year = item.Year,
                    Color = item.Color,
                    Vin = item.Vin,
                    OwnerName = item.Client!.BusinessName == null || item.Client.BusinessName == ""
                        ? item.Client.FirstName + " " + item.Client.LastName
                        : item.Client.BusinessName,
                    LastMileage = item.Mileage
                })
                .FirstOrDefaultAsync();

            if (history == null)
                return Fail<VehicleHistoryDTO>(nameof(Resource.Generic_IdNotFound));

            var query = _context.WorkOrders
                .AsNoTracking()
                .Where(order => order.CorporationId == user.CorporationId && order.VehicleId == vehicleId);

            history.VisitCount = await query.CountAsync();
            history.LastVisit = await query.MaxAsync(order => order.DateCreated);
            history.LastMileage = await query
                .Where(order => order.Mileage != null)
                .OrderByDescending(order => order.DateCreated)
                .Select(order => order.Mileage)
                .FirstOrDefaultAsync() ?? history.LastMileage;
            history.TotalSpent = await _context.Sells
                .Where(sell => sell.CorporationId == user.CorporationId && !sell.Cancelled && sell.WorkOrder!.VehicleId == vehicleId)
                .SumAsync(sell => sell.Total);

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            history.Visits = await query
                .OrderByDescending(order => order.DateCreated)
                .Paginate(pagination)
                .Select(order => new VehicleVisitDTO
                {
                    WorkOrderId = order.WorkOrderId,
                    WorkOrderNumber = order.WorkOrderNumber,
                    DateCreated = order.DateCreated,
                    Status = order.Status,
                    Plate = order.VehiclePlate,
                    Mileage = order.Mileage,
                    Total = _context.Sells
                        .Where(sell => sell.WorkOrderId == order.WorkOrderId && !sell.Cancelled)
                        .Select(sell => (decimal?)sell.Total)
                        .FirstOrDefault() ?? order.Total,
                    SellId = _context.Sells
                        .Where(sell => sell.WorkOrderId == order.WorkOrderId && !sell.Cancelled)
                        .Select(sell => (Guid?)sell.SellId)
                        .FirstOrDefault(),
                    EntryPhotos = _context.WorkOrderEntryPhotos.Count(photo => photo.WorkOrderId == order.WorkOrderId),
                    Services = order.Details!
                        .Select(detail => new VehicleVisitServiceDTO
                        {
                            WorkOrderDetailId = detail.WorkOrderDetailId,
                            Name = detail.ServiceClient!.ServiceName,
                            TechnicianName = detail.Technician!.FirstName + " " + detail.Technician.LastName,
                            Photos = _context.WorkOrderDetailImages.Count(image => image.WorkOrderDetailId == detail.WorkOrderDetailId)
                        })
                        .ToList(),
                    Parts = order.Parts!
                        .Select(part => new VehicleVisitPartDTO
                        {
                            Name = part.Product!.Name,
                            Quantity = part.Quantity
                        })
                        .ToList()
                })
                .ToListAsync();

            return Success(history);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<VehicleHistoryDTO>(exception);
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private ActionResponse<T> Fail<T>(string resourceName)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[resourceName]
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
