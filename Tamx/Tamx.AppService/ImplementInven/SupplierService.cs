using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementInven;

public class SupplierService : ISupplierService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public SupplierService(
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

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            List<GuidItemModel> list = await _context.Suppliers
                .AsNoTracking()
                .Where(supplier => supplier.CorporationId == user.CorporationId && supplier.Active)
                .OrderBy(supplier => supplier.Name)
                .Select(supplier => new GuidItemModel { Value = supplier.SupplierId, Name = supplier.Name })
                .ToListAsync();

            list.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_Supplier)] });

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<SupplierListDTO>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<SupplierListDTO>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            var query = _context.Suppliers
                .AsNoTracking()
                .Where(supplier => supplier.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(supplier => supplier.Name.Contains(filter) || supplier.Document!.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<SupplierListDTO> result = await query
                .OrderBy(supplier => supplier.Name)
                .Paginate(pagination)
                .Select(supplier => new SupplierListDTO
                {
                    SupplierId = supplier.SupplierId,
                    Name = supplier.Name,
                    DocumentName = supplier.DocumentType!.DocumentName,
                    Document = supplier.Document,
                    PhoneNumber = supplier.PhoneNumber,
                    ContactName = supplier.ContactName,
                    Active = supplier.Active
                })
                .ToListAsync();

            return Success<IEnumerable<SupplierListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<SupplierListDTO>>(exception);
        }
    }

    public async Task<ActionResponse<Supplier>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<Supplier>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Supplier? supplier = await _context.Suppliers
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.SupplierId == id && item.CorporationId == user.CorporationId);

            return supplier == null
                ? Fail<Supplier>(_localizer[nameof(Resource.Generic_IdNotFound)])
                : Success(supplier);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Supplier>(exception);
        }
    }

    public async Task<ActionResponse<Supplier>> AddAsync(Supplier model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Supplier>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Normalize(model);
            model.CorporationId = user.CorporationId!.Value;

            if (await NameExistsAsync(model)) return await FailRollbackAsync<Supplier>(_localizer[nameof(Resource.Inv_SupplierNameExists)]);

            _context.Suppliers.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Supplier>(exception);
        }
    }

    public async Task<ActionResponse<Supplier>> UpdateAsync(Supplier model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Supplier>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Supplier? current = await _context.Suppliers
                .FirstOrDefaultAsync(item => item.SupplierId == model.SupplierId && item.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<Supplier>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            Normalize(model);
            model.CorporationId = current.CorporationId;

            if (await NameExistsAsync(model)) return await FailRollbackAsync<Supplier>(_localizer[nameof(Resource.Inv_SupplierNameExists)]);

            current.Name = model.Name;
            current.DocumentTypeId = model.DocumentTypeId;
            current.Document = model.Document;
            current.PhoneNumber = model.PhoneNumber;
            current.Email = model.Email;
            current.Address = model.Address;
            current.ContactName = model.ContactName;
            current.Active = model.Active;
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Supplier>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Supplier? current = await _context.Suppliers
                .FirstOrDefaultAsync(item => item.SupplierId == id && item.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            if (await _context.Purchases.AnyAsync(purchase => purchase.SupplierId == id))
                return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Inv_SupplierInUse)]);

            _context.Suppliers.Remove(current);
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

    private async Task<ActionResponse<T>> FailRollbackAsync<T>(string message)
    {
        await _transaction.RollbackTransactionAsync();
        return Fail<T>(message);
    }

    private static void Normalize(Supplier model)
    {
        model.Name = model.Name.Trim();
        model.Document = model.Document?.Trim();
        model.DocumentTypeId = model.DocumentTypeId == Guid.Empty ? null : model.DocumentTypeId;
        model.DocumentType = null;
        model.Corporation = null;
    }

    private Task<bool> NameExistsAsync(Supplier model)
    {
        return _context.Suppliers.AnyAsync(supplier =>
            supplier.CorporationId == model.CorporationId &&
            supplier.Name == model.Name &&
            supplier.SupplierId != model.SupplierId);
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
