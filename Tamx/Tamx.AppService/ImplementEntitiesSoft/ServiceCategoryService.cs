using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ItemsGeneric;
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

namespace Tamx.AppService.ImplementEntitiesSoft;

public class ServiceCategoryService : IServiceCategoryService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ServiceCategoryService(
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

    public async Task<ActionResponse<IEnumerable<ServiceCategory>>> ComboAsync(string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<ServiceCategory>>(nameof(Resource.Generic_AuthIdFail));

            var categories = await _context.ServiceCategories
                .AsNoTracking()
                .Where(category => category.CorporationId == user.CorporationId && category.Active)
                .OrderBy(category => category.Name)
                .ToListAsync();

            return Success<IEnumerable<ServiceCategory>>(categories);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ServiceCategory>>(exception);
        }
    }

    //Autocompletar: hasta 20 coincidencias de la corporacion
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.ServiceCategories
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(filter))
            {
                query = query.Where(item =>
                    EF.Functions.Like(item.Name, $"%{filter.Trim()}%"));
            }

            var items = await query
                .OrderBy(item => item.Name)
                .Take(20)
                .Select(item => new GuidItemModel { Value = item.ServiceCategoryId, Name = item.Name })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(items);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ServiceCategory>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<ServiceCategory>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.ServiceCategories
                .AsNoTracking()
                .Include(category => category.ServiceClients)
                .Where(category => category.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                query = query.Where(category =>
                    EF.Functions.Like(category.Name, $"%{pagination.Filter.Trim()}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var categories = await query
                .OrderBy(category => category.Name)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<ServiceCategory>>(categories);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ServiceCategory>>(exception);
        }
    }

    public async Task<ActionResponse<ServiceCategory>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<ServiceCategory>(nameof(Resource.Generic_AuthIdFail));

            var category = await _context.ServiceCategories
                .AsNoTracking()
                .Include(item => item.ServiceClients)
                .FirstOrDefaultAsync(item => item.ServiceCategoryId == id
                                          && item.CorporationId == user.CorporationId);

            return category == null
                ? Fail<ServiceCategory>(nameof(Resource.Generic_IdNotFound))
                : Success(category);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ServiceCategory>(exception);
        }
    }

    public async Task<ActionResponse<ServiceCategory>> AddAsync(
        ServiceCategory model,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<ServiceCategory>(nameof(Resource.Generic_AuthIdFail));

            if (string.IsNullOrWhiteSpace(model.Name))
                return Fail<ServiceCategory>(nameof(Resource.Generic_InvalidModel));

            model.Name = model.Name.Trim();
            model.CorporationId = user.CorporationId!.Value;

            await _transaction.BeginTransactionAsync();
            _context.ServiceCategories.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ServiceCategory>(exception);
        }
    }

    public async Task<ActionResponse<ServiceCategory>> UpdateAsync(
        ServiceCategory model,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<ServiceCategory>(nameof(Resource.Generic_AuthIdFail));

            var category = await _context.ServiceCategories
                .FirstOrDefaultAsync(item => item.ServiceCategoryId == model.ServiceCategoryId
                                          && item.CorporationId == user.CorporationId);

            if (category == null)
                return Fail<ServiceCategory>(nameof(Resource.Generic_IdNotFound));

            if (string.IsNullOrWhiteSpace(model.Name))
                return Fail<ServiceCategory>(nameof(Resource.Generic_InvalidModel));

            await _transaction.BeginTransactionAsync();
            category.Name = model.Name.Trim();
            category.Active = model.Active;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(category);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ServiceCategory>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

            var category = await _context.ServiceCategories
                .FirstOrDefaultAsync(item => item.ServiceCategoryId == id
                                          && item.CorporationId == user.CorporationId);

            if (category == null)
                return Fail<bool>(nameof(Resource.Generic_IdNotFound));

            await _transaction.BeginTransactionAsync();
            _context.ServiceCategories.Remove(category);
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
