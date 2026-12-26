using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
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

    public async Task<ActionResponse<IEnumerable<WorkOrder>>> GetAsync(Guid vehicleId, PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<WorkOrder>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.WorkOrders
                .AsNoTracking()
                .Include(order => order.Vehicle)
                .Include(order => order.Client)
                .Include(order => order.Details!)
                    .ThenInclude(detail => detail.ServiceClient)
                .Include(order => order.Details!)
                    .ThenInclude(detail => detail.Product)
                .Where(order => order.CorporationId == user.CorporationId
                             && order.VehicleId == vehicleId);

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var orders = await query
                .OrderByDescending(order => order.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<WorkOrder>>(orders);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrder>>(exception);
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
