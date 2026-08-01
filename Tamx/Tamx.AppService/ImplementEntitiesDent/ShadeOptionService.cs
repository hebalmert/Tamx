using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesDent;

public class ShadeOptionService : IShadeOptionService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ShadeOptionService(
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

    public async Task<ActionResponse<IEnumerable<ShadeOption>>> ComboAsync(Guid scaleId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<ShadeOption>>(nameof(Resource.Generic_AuthIdFail));
            }

            var options = await _context.ShadeOptions
                .AsNoTracking()
                .Where(x =>
                    x.CorporationId == user.CorporationId &&
                    x.ShadeScaleId == scaleId &&
                    x.Active)
                .OrderBy(x => x.Code)
                .ToListAsync();

            return Success<IEnumerable<ShadeOption>>(options);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ShadeOption>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ShadeOption>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<ShadeOption>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.ShadeOptions
                .AsNoTracking()
                .Where(x =>
                    x.CorporationId == user.CorporationId &&
                    x.ShadeScaleId == pagination.GuidId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();

                query = query.Where(x =>
                    EF.Functions.Like(x.Code, $"%{filter}%") ||
                    EF.Functions.Like(x.Name, $"%{filter}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var options = await query
                .OrderBy(x => x.Code)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<ShadeOption>>(options);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ShadeOption>>(exception);
        }
    }

    public async Task<ActionResponse<ShadeOption>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<ShadeOption>(nameof(Resource.Generic_AuthIdFail));
            }

            var model = await _context.ShadeOptions
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.ShadeOptionId == id &&
                    x.CorporationId == user.CorporationId);

            if (model == null)
            {
                return Fail<ShadeOption>(nameof(Resource.Generic_IdNotFound));
            }

            return Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ShadeOption>(exception);
        }
    }

    public async Task<ActionResponse<ShadeOption>> AddAsync(ShadeOption model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_AuthIdFail));
        }

        if (string.IsNullOrWhiteSpace(model.Code) ||
            string.IsNullOrWhiteSpace(model.Name) ||
            model.ShadeScaleId == Guid.Empty)
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_InvalidModel));
        }

        if (!await ScaleExists(model.ShadeScaleId, user.CorporationId!.Value))
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_IdNotFound));
        }

        model.Code = model.Code.Trim().ToUpperInvariant();
        model.Name = model.Name.Trim();
        model.CorporationId = user.CorporationId.Value;

        try
        {
            await _transaction.BeginTransactionAsync();
            _context.ShadeOptions.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ShadeOption>(exception);
        }
    }

    public async Task<ActionResponse<ShadeOption>> UpdateAsync(ShadeOption model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_AuthIdFail));
        }

        var current = await _context.ShadeOptions
            .FirstOrDefaultAsync(x =>
                x.ShadeOptionId == model.ShadeOptionId &&
                x.CorporationId == user.CorporationId);

        if (current == null)
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_IdNotFound));
        }

        if (string.IsNullOrWhiteSpace(model.Code) ||
            string.IsNullOrWhiteSpace(model.Name) ||
            model.ShadeScaleId == Guid.Empty)
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_InvalidModel));
        }

        if (!await ScaleExists(model.ShadeScaleId, user.CorporationId!.Value))
        {
            return Fail<ShadeOption>(nameof(Resource.Generic_IdNotFound));
        }

        current.ShadeScaleId = model.ShadeScaleId;
        current.Code = model.Code.Trim().ToUpperInvariant();
        current.Name = model.Name.Trim();
        current.Active = model.Active;

        try
        {
            await _transaction.SaveChangesAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ShadeOption>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
        }

        var model = await _context.ShadeOptions
            .FirstOrDefaultAsync(x =>
                x.ShadeOptionId == id &&
                x.CorporationId == user.CorporationId);

        if (model == null)
        {
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));
        }

        try
        {
            _context.ShadeOptions.Remove(model);
            await _transaction.SaveChangesAsync();

            return Success(true);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private Task<bool> ScaleExists(Guid scaleId, int corporationId)
    {
        return _context.ShadeScales.AnyAsync(x =>
            x.ShadeScaleId == scaleId &&
            x.CorporationId == corporationId);
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);

        return user?.CorporationId == null ? null : user;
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
