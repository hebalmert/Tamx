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

public class ServiceClientService : IServiceClientService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ServiceClientService(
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

    public async Task<ActionResponse<IEnumerable<ServiceClient>>> ComboAsync(
        Guid categoryId,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<ServiceClient>>(nameof(Resource.Generic_AuthIdFail));

            var services = await _context.ServiceClients
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId
                            && item.ServiceCategoryId == categoryId
                            && item.Active)
                .OrderBy(item => item.ServiceName)
                .ToListAsync();

            return Success<IEnumerable<ServiceClient>>(services);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ServiceClient>>(exception);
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

            var query = _context.ServiceClients
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(filter))
            {
                query = query.Where(item =>
                    EF.Functions.Like(item.ServiceName, $"%{filter.Trim()}%"));
            }

            var items = await query
                .OrderBy(item => item.ServiceName)
                .Take(20)
                .Select(item => new GuidItemModel { Value = item.ServiceClientId, Name = item.ServiceName })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(items);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ServiceClient>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<ServiceClient>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.ServiceClients
                .AsNoTracking()
                .Include(item => item.Tax)
                .Where(item => item.CorporationId == user.CorporationId
                            && (pagination.GuidId == null || item.ServiceCategoryId == pagination.GuidId));

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                query = query.Where(item =>
                    EF.Functions.Like(item.ServiceName, $"%{pagination.Filter.Trim()}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var services = await query
                .OrderBy(item => item.ServiceName)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<ServiceClient>>(services);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ServiceClient>>(exception);
        }
    }

    public async Task<ActionResponse<ServiceClient>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<ServiceClient>(nameof(Resource.Generic_AuthIdFail));

            var service = await _context.ServiceClients
                .AsNoTracking()
                .Include(item => item.Tax)
                .FirstOrDefaultAsync(item => item.ServiceClientId == id
                                          && item.CorporationId == user.CorporationId);

            return service == null
                ? Fail<ServiceClient>(nameof(Resource.Generic_IdNotFound))
                : Success(service);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ServiceClient>(exception);
        }
    }

    public async Task<ActionResponse<ServiceClient>> AddAsync(
        ServiceClient model,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<ServiceClient>(nameof(Resource.Generic_AuthIdFail));

            if (string.IsNullOrWhiteSpace(model.ServiceName)
                || model.ServiceCategoryId == Guid.Empty
                || model.TaxId == Guid.Empty)
            {
                return Fail<ServiceClient>(nameof(Resource.Generic_InvalidModel));
            }

            if (!string.IsNullOrWhiteSpace(model.ExternalCode)
                && await _context.ServiceClients.AnyAsync(item =>
                    item.CorporationId == user.CorporationId
                    && item.ExternalCode == model.ExternalCode.Trim()))
            {
                return Fail<ServiceClient>(nameof(Resource.Db_Duplicate));
            }

            model.ServiceName = model.ServiceName.Trim();
            model.ServiceCode = await GenerateServiceCodeAsync(user.CorporationId.Value);
            model.ExternalCode = string.IsNullOrWhiteSpace(model.ExternalCode)
                ? null
                : model.ExternalCode.Trim();
            model.CorporationId = user.CorporationId!.Value;
            model.Gain = ProfitMargin.Percent(model.Cost, model.Price);

            await _transaction.BeginTransactionAsync();
            _context.ServiceClients.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ServiceClient>(exception);
        }
    }

    public async Task<ActionResponse<ServiceClient>> UpdateAsync(
        ServiceClient model,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<ServiceClient>(nameof(Resource.Generic_AuthIdFail));

            var service = await _context.ServiceClients
                .FirstOrDefaultAsync(item => item.ServiceClientId == model.ServiceClientId
                                          && item.CorporationId == user.CorporationId);

            if (service == null)
                return Fail<ServiceClient>(nameof(Resource.Generic_IdNotFound));

            if (string.IsNullOrWhiteSpace(model.ServiceName)
                || model.ServiceCategoryId == Guid.Empty
                || model.TaxId == Guid.Empty)
            {
                return Fail<ServiceClient>(nameof(Resource.Generic_InvalidModel));
            }

            if (!string.IsNullOrWhiteSpace(model.ExternalCode)
                && await _context.ServiceClients.AnyAsync(item =>
                    item.CorporationId == user.CorporationId
                    && item.ExternalCode == model.ExternalCode.Trim()
                    && item.ServiceClientId != model.ServiceClientId))
            {
                return Fail<ServiceClient>(nameof(Resource.Db_Duplicate));
            }

            await _transaction.BeginTransactionAsync();
            service.ServiceCategoryId = model.ServiceCategoryId;
            service.ServiceName = model.ServiceName.Trim();
            service.ExternalCode = string.IsNullOrWhiteSpace(model.ExternalCode)
                ? null
                : model.ExternalCode.Trim();
            service.Description = model.Description;
            service.Cost = model.Cost;
            service.TaxId = model.TaxId;
            service.Price = model.Price;
            service.Gain = ProfitMargin.Percent(model.Cost, model.Price);
            service.Active = model.Active;
            service.EstimatedHours = model.EstimatedHours;
            service.RequiresProduct = model.RequiresProduct;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(service);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ServiceClient>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

            var service = await _context.ServiceClients
                .FirstOrDefaultAsync(item => item.ServiceClientId == id
                                          && item.CorporationId == user.CorporationId);

            if (service == null)
                return Fail<bool>(nameof(Resource.Generic_IdNotFound));

            await _transaction.BeginTransactionAsync();
            _context.ServiceClients.Remove(service);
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

    private async Task<string> GenerateServiceCodeAsync(int corporationId)
    {
        var number = await _context.ServiceClients
            .Where(item => item.CorporationId == corporationId)
            .CountAsync() + 1;

        string code;

        do
        {
            code = $"SRV-{number:000000}";
            number++;
        }
        while (await _context.ServiceClients.AnyAsync(item =>
            item.CorporationId == corporationId
            && item.ServiceCode == code));

        return code;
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
