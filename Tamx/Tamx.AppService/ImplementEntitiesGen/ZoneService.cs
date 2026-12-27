using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesGen;

public class ZoneService : IZoneService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ZoneService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<Zone>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<Zone>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.Zones
                .AsNoTracking()
                .Include(zone => zone.State)
                .Include(zone => zone.City)
                .Where(zone => zone.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                query = query.Where(zone =>
                    EF.Functions.Like(zone.ZoneName, $"%{pagination.Filter.Trim()}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var zones = await query
                .OrderBy(zone => zone.ZoneName)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<Zone>>(zones);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Zone>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<Zone>>> ComboAsync(int cityId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<Zone>>(nameof(Resource.Generic_AuthIdFail));

            var zones = await _context.Zones
                .AsNoTracking()
                .Where(zone => zone.CorporationId == user.CorporationId
                            && zone.CityId == cityId
                            && zone.Active)
                .OrderBy(zone => zone.ZoneName)
                .ToListAsync();

            zones.Insert(0, new Zone
            {
                ZoneId = Guid.Empty,
                ZoneName = _localizer[nameof(Resource.Select_Zone)].Value
            });

            return Success<IEnumerable<Zone>>(zones);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Zone>>(exception);
        }
    }

    public async Task<ActionResponse<Zone>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<Zone>(nameof(Resource.Generic_AuthIdFail));

            var zone = await _context.Zones
                .AsNoTracking()
                .Include(item => item.State)
                .Include(item => item.City)
                .FirstOrDefaultAsync(item => item.ZoneId == id
                                          && item.CorporationId == user.CorporationId);

            return zone == null
                ? Fail<Zone>(nameof(Resource.Generic_IdNotFound))
                : Success(zone);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Zone>(exception);
        }
    }

    public async Task<ActionResponse<Zone>> AddAsync(Zone model, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<Zone>(nameof(Resource.Generic_AuthIdFail));

            if (string.IsNullOrWhiteSpace(model.ZoneName)
                || model.StateId <= 0
                || model.CityId <= 0)
            {
                return Fail<Zone>(nameof(Resource.Generic_InvalidModel));
            }

            model.ZoneId = Guid.Empty;
            model.ZoneName = model.ZoneName.Trim();
            model.CorporationId = user.CorporationId!.Value;

            await _transaction.BeginTransactionAsync();
            _context.Zones.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Zone>(exception);
        }
    }

    public async Task<ActionResponse<Zone>> UpdateAsync(Zone model, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<Zone>(nameof(Resource.Generic_AuthIdFail));

            var zone = await _context.Zones
                .FirstOrDefaultAsync(item => item.ZoneId == model.ZoneId
                                          && item.CorporationId == user.CorporationId);

            if (zone == null)
                return Fail<Zone>(nameof(Resource.Generic_IdNotFound));

            await _transaction.BeginTransactionAsync();
            zone.StateId = model.StateId;
            zone.CityId = model.CityId;
            zone.ZoneName = model.ZoneName.Trim();
            zone.Active = model.Active;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(zone);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Zone>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

            var zone = await _context.Zones
                .FirstOrDefaultAsync(item => item.ZoneId == id
                                          && item.CorporationId == user.CorporationId);

            if (zone == null)
                return Fail<bool>(nameof(Resource.Generic_IdNotFound));

            await _transaction.BeginTransactionAsync();
            _context.Zones.Remove(zone);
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
