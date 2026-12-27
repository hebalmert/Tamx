using Tamx.Domain.EntitiesInvenDTO;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementInven;

public class ProductStorageService : IProductStorageService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _http;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ProductStorageService(
        DataContext context,
        IHttpContextAccessor http,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _http = http;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<ProductStorage>>> ComboAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<ProductStorage>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            List<ProductStorage> list = await _context.ProductStorages
                .AsNoTracking()
                .Where(storage => storage.CorporationId == user.CorporationId && storage.Active)
                .OrderBy(storage => storage.StorageName)
                .ToListAsync();

            return Success<IEnumerable<ProductStorage>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ProductStorage>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ProductStorageListDTO>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<ProductStorageListDTO>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            var query = _context.ProductStorages
                .AsNoTracking()
                .Where(storage => storage.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(storage => storage.StorageName.Contains(filter));
            }

            await _http.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<ProductStorageListDTO> result = await query
                .OrderBy(storage => storage.StorageName)
                .Paginate(pagination)
                .Select(storage => new ProductStorageListDTO
                {
                    ProductStorageId = storage.ProductStorageId,
                    StorageName = storage.StorageName,
                    WorkshopName = storage.Workshop!.Name,
                    Active = storage.Active
                })
                .ToListAsync();

            return Success<IEnumerable<ProductStorageListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ProductStorageListDTO>>(exception);
        }
    }

    public async Task<ActionResponse<ProductStorage>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<ProductStorage>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            ProductStorage? storage = await _context.ProductStorages
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.ProductStorageId == id && item.CorporationId == user.CorporationId);

            return storage == null
                ? Fail<ProductStorage>(_localizer[nameof(Resource.Generic_IdNotFound)])
                : Success(storage);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ProductStorage>(exception);
        }
    }

    public async Task<ActionResponse<ProductStorage>> AddAsync(ProductStorage model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            if (string.IsNullOrWhiteSpace(model.StorageName)) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Inv_StorageNameRequired)]);

            if (!await WorkshopIsValidAsync(model.WorkshopId, user.CorporationId!.Value)) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Workshop_Required)]);

            model.StorageName = model.StorageName.Trim();
            model.CorporationId = user.CorporationId!.Value;
            model.Workshop = null;

            _context.ProductStorages.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ProductStorage>(exception);
        }
    }

    public async Task<ActionResponse<ProductStorage>> UpdateAsync(ProductStorage model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            if (string.IsNullOrWhiteSpace(model.StorageName)) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Inv_StorageNameRequired)]);

            ProductStorage? current = await _context.ProductStorages
                .FirstOrDefaultAsync(item => item.ProductStorageId == model.ProductStorageId && item.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            if (!await WorkshopIsValidAsync(model.WorkshopId, current.CorporationId)) return await FailRollbackAsync<ProductStorage>(_localizer[nameof(Resource.Workshop_Required)]);

            current.StorageName = model.StorageName.Trim();
            current.WorkshopId = model.WorkshopId;
            current.Active = model.Active;
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ProductStorage>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            ProductStorage? current = await _context.ProductStorages
                .FirstOrDefaultAsync(item => item.ProductStorageId == id && item.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            bool inUse = await _context.ProductStocks.AnyAsync(item => item.ProductStorageId == id)
                || await _context.InventoryMovements.AnyAsync(item => item.ProductStorageId == id)
                || await _context.Purchases.AnyAsync(item => item.ProductStorageId == id);
            if (inUse) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Inv_StorageInUse)]);

            _context.ProductStorages.Remove(current);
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

    private Task<bool> WorkshopIsValidAsync(Guid? workshopId, int corporationId)
    {
        return _context.Workshops.AnyAsync(item => item.WorkshopId == workshopId && item.CorporationId == corporationId);
    }

    private async Task<ActionResponse<T>> FailRollbackAsync<T>(string message)
    {
        await _transaction.RollbackTransactionAsync();
        return Fail<T>(message);
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
