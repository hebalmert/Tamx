using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesGen;

public class TaxService : ITaxService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public TaxService(DataContext context, IHttpContextAccessor httpContextAccessor, ITransactionManager transaction,
        IUserHelper users, HttpErrorHandler errors, IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            var result = await _context.Taxes.AsNoTracking().Where(x => x.CorporationId == user.CorporationId && x.Active)
                .OrderBy(x => x.TaxName).Select(x => new GuidItemModel { Value = x.TaxId, Name = x.TaxName }).ToListAsync();
            result.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = "[Seleccione impuesto]" });
            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(ex);
        }
    }

    public async Task<ActionResponse<IEnumerable<Tax>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<IEnumerable<Tax>>(nameof(Resource.Generic_AuthIdFail));
            var query = _context.Taxes.AsNoTracking().Where(x => x.CorporationId == user.CorporationId);
            if (!string.IsNullOrWhiteSpace(pagination.Filter))
                query = query.Where(x => EF.Functions.Like(x.TaxName, $"%{pagination.Filter.Trim()}%"));
            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            return Success<IEnumerable<Tax>>(await query.OrderBy(x => x.TaxName).Paginate(pagination).ToListAsync());
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Tax>>(ex);
        }
    }

    public async Task<ActionResponse<Tax>> GetAsync(Guid id, string username)
    {
        try
        {
            if (id == Guid.Empty) return Fail<Tax>(nameof(Resource.Generic_InvalidId));
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<Tax>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Taxes.AsNoTracking().FirstOrDefaultAsync(x => x.TaxId == id && x.CorporationId == user.CorporationId);
            return model == null ? Fail<Tax>(nameof(Resource.Generic_IdNotFound)) : Success(model);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<Tax>(ex);
        }
    }

    public async Task<ActionResponse<Tax>> AddAsync(Tax model, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<Tax>(nameof(Resource.Generic_AuthIdFail));
            if (string.IsNullOrWhiteSpace(model.TaxName) || model.Rate is < 0 or > 100) return Fail<Tax>(nameof(Resource.Generic_InvalidModel));
            if (await NameExistsAsync(model.TaxName, user.CorporationId!.Value, null)) return Fail<Tax>(nameof(Resource.Db_Duplicate));
            await _transaction.BeginTransactionAsync();
            model.TaxId = Guid.Empty;
            model.TaxName = model.TaxName.Trim();
            model.CorporationId = user.CorporationId.Value;
            _context.Taxes.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Tax>(exception);
        }
    }

    public async Task<ActionResponse<Tax>> UpdateAsync(Tax model, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<Tax>(nameof(Resource.Generic_AuthIdFail));
            if (model.TaxId == Guid.Empty || string.IsNullOrWhiteSpace(model.TaxName) || model.Rate is < 0 or > 100) return Fail<Tax>(nameof(Resource.Generic_InvalidModel));
            var current = await _context.Taxes.FirstOrDefaultAsync(x => x.TaxId == model.TaxId && x.CorporationId == user.CorporationId);
            if (current == null) return Fail<Tax>(nameof(Resource.Generic_IdNotFound));
            if (await NameExistsAsync(model.TaxName, user.CorporationId!.Value, model.TaxId)) return Fail<Tax>(nameof(Resource.Db_Duplicate));
            await _transaction.BeginTransactionAsync();
            current.TaxName = model.TaxName.Trim();
            current.Rate = model.Rate;
            current.Active = model.Active;
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Tax>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Taxes.FirstOrDefaultAsync(x => x.TaxId == id && x.CorporationId == user.CorporationId);
            if (model == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            await _transaction.BeginTransactionAsync();
            _context.Taxes.Remove(model);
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
    private Task<bool> NameExistsAsync(string name, int corporationId, Guid? currentId)
    {
        return _context.Taxes.AnyAsync(x =>
            x.CorporationId == corporationId
            && x.TaxName == name.Trim()
            && (!currentId.HasValue || x.TaxId != currentId));
    }
    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
}
