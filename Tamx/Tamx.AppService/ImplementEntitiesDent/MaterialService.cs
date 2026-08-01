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

public class ProductService : IProductService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ProductService(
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

    public async Task<ActionResponse<IEnumerable<Product>>> ComboAsync(Guid categoryId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<Product>>(nameof(Resource.Generic_AuthIdFail));
            }

            var products = await _context.Products
                .AsNoTracking()
                .Where(x =>
                    x.CorporationId == user.CorporationId &&
                    x.ProductCategoryId == categoryId &&
                    x.Active)
                .OrderBy(x => x.Name)
                .ToListAsync();

            return Success<IEnumerable<Product>>(products);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Product>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<Product>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<Product>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.Products
                .AsNoTracking()
                .Where(x =>
                    x.CorporationId == user.CorporationId &&
                    x.ProductCategoryId == pagination.GuidId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.Name, $"%{pagination.Filter.Trim()}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var products = await query
                .OrderBy(x => x.Name)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<Product>>(products);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Product>>(exception);
        }
    }

    public async Task<ActionResponse<Product>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<Product>(nameof(Resource.Generic_AuthIdFail));
            }

            var model = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.ProductId == id &&
                    x.CorporationId == user.CorporationId);

            if (model == null)
            {
                return Fail<Product>(nameof(Resource.Generic_IdNotFound));
            }

            return Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Product>(exception);
        }
    }

    public async Task<ActionResponse<Product>> AddAsync(Product model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<Product>(nameof(Resource.Generic_AuthIdFail));
        }

        if (string.IsNullOrWhiteSpace(model.Name) ||
            model.ProductCategoryId == Guid.Empty)
        {
            return Fail<Product>(nameof(Resource.Generic_InvalidModel));
        }

        if (!await CategoryExistsAsync(model.ProductCategoryId, user.CorporationId!.Value))
        {
            return Fail<Product>(nameof(Resource.Generic_IdNotFound));
        }

        if (model.TaxId.HasValue && !await TaxExistsAsync(model.TaxId.Value, user.CorporationId.Value))
        {
            return Fail<Product>(nameof(Resource.Generic_IdNotFound));
        }

        model.Name = model.Name.Trim();
        model.Description = string.IsNullOrWhiteSpace(model.Description)
            ? null
            : model.Description.Trim();
        model.CorporationId = user.CorporationId.Value;

        try
        {
            await _transaction.BeginTransactionAsync();
            _context.Products.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Product>(exception);
        }
    }

    public async Task<ActionResponse<Product>> UpdateAsync(Product model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<Product>(nameof(Resource.Generic_AuthIdFail));
        }

        var current = await _context.Products
            .FirstOrDefaultAsync(x =>
                x.ProductId == model.ProductId &&
                x.CorporationId == user.CorporationId);

        if (current == null)
        {
            return Fail<Product>(nameof(Resource.Generic_IdNotFound));
        }

        if (string.IsNullOrWhiteSpace(model.Name) ||
            model.ProductCategoryId == Guid.Empty)
        {
            return Fail<Product>(nameof(Resource.Generic_InvalidModel));
        }

        if (!await CategoryExistsAsync(model.ProductCategoryId, user.CorporationId!.Value))
        {
            return Fail<Product>(nameof(Resource.Generic_IdNotFound));
        }

        if (model.TaxId.HasValue && !await TaxExistsAsync(model.TaxId.Value, user.CorporationId.Value))
        {
            return Fail<Product>(nameof(Resource.Generic_IdNotFound));
        }

        current.ProductCategoryId = model.ProductCategoryId;
        current.Name = model.Name.Trim();
        current.Description = string.IsNullOrWhiteSpace(model.Description)
            ? null
            : model.Description.Trim();
        current.Cost = model.Cost;
        current.Price = model.Price;
        current.TaxId = model.TaxId;
        current.Active = model.Active;

        try
        {
            await _transaction.SaveChangesAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Product>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
        }

        var model = await _context.Products
            .FirstOrDefaultAsync(x =>
                x.ProductId == id &&
                x.CorporationId == user.CorporationId);

        if (model == null)
        {
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));
        }

        try
        {
            _context.Products.Remove(model);
            await _transaction.SaveChangesAsync();

            return Success(true);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private async Task<bool> CategoryExistsAsync(Guid id, int corporationId)
    {
        return await _context.ProductCategories.AnyAsync(x =>
            x.ProductCategoryId == id &&
            x.CorporationId == corporationId);
    }

    private async Task<bool> TaxExistsAsync(Guid id, int corporationId)
    {
        return await _context.Taxes.AnyAsync(x =>
            x.TaxId == id &&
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
