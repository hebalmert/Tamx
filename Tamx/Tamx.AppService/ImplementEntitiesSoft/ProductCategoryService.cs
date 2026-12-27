using Tamx.DomainLogic.ItemsGeneric;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class ProductCategoryService : IProductCategoryService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ProductCategoryService(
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

    public async Task<ActionResponse<IEnumerable<ProductCategory>>> ComboAsync(string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<IEnumerable<ProductCategory>>(nameof(Resource.Generic_AuthIdFail));
            }

            var categories = await _context.ProductCategories
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId && x.Active)
                .OrderBy(x => x.Name)
                .ToListAsync();

            return Success<IEnumerable<ProductCategory>>(categories);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ProductCategory>>(exception);
        }
    }

    //Autocompletar: hasta 20 coincidencias de la corporacion
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.ProductCategories
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(filter))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.Name, $"%{filter.Trim()}%"));
            }

            var items = await query
                .OrderBy(x => x.Name)
                .Take(20)
                .Select(x => new GuidItemModel { Value = x.ProductCategoryId, Name = x.Name })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(items);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ProductCategory>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<IEnumerable<ProductCategory>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.ProductCategories
                .AsNoTracking()
                .Include(x => x.Products)
                .Where(x => x.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.Name, $"%{pagination.Filter.Trim()}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var categories = await query
                .OrderBy(x => x.Name)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<ProductCategory>>(categories);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ProductCategory>>(exception);
        }
    }

    public async Task<ActionResponse<ProductCategory>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_AuthIdFail));
            }

            var model = await _context.ProductCategories
                .AsNoTracking()
                .Include(x => x.Products)
                .FirstOrDefaultAsync(x =>
                    x.ProductCategoryId == id &&
                    x.CorporationId == user.CorporationId);

            if (model == null)
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_IdNotFound));
            }

            return Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<ProductCategory>(exception);
        }
    }

    public async Task<ActionResponse<ProductCategory>> AddAsync(ProductCategory model, string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_AuthIdFail));
            }

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_InvalidModel));
            }

            model.Name = model.Name.Trim();
            model.CorporationId = user.CorporationId.Value;

            await _transaction.BeginTransactionAsync();
            _context.ProductCategories.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ProductCategory>(exception);
        }
    }

    public async Task<ActionResponse<ProductCategory>> UpdateAsync(ProductCategory model, string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_AuthIdFail));
            }

            var current = await _context.ProductCategories
                .FirstOrDefaultAsync(x =>
                    x.ProductCategoryId == model.ProductCategoryId &&
                    x.CorporationId == user.CorporationId);

            if (current == null)
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_IdNotFound));
            }

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return Fail<ProductCategory>(nameof(Resource.Generic_InvalidModel));
            }

            await _transaction.BeginTransactionAsync();
            current.Name = model.Name.Trim();
            current.Active = model.Active;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<ProductCategory>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            }

            var model = await _context.ProductCategories
                .FirstOrDefaultAsync(x =>
                    x.ProductCategoryId == id &&
                    x.CorporationId == user.CorporationId);

            if (model == null)
            {
                return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            }

            await _transaction.BeginTransactionAsync();
            _context.ProductCategories.Remove(model);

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
