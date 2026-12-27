using Tamx.DomainLogic.ItemsGeneric;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class ProductService : IProductService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly IFileStorage _files;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly ImgSetting _images;

    public ProductService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        IFileStorage files,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IOptions<ImgSetting> images)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _files = files;
        _errors = errors;
        _localizer = localizer;
        _images = images.Value;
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

    //Autocompletar: hasta 20 coincidencias de la corporacion
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchAsync(string username, string? filter)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.Products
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
                .Select(x => new GuidItemModel { Value = x.ProductId, Name = x.Name })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(items);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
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
                .Include(x => x.Tax)
                .Where(x =>
                    x.CorporationId == user.CorporationId &&
                    (pagination.GuidId == null || x.ProductCategoryId == pagination.GuidId));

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

            await SetImageUrlsAsync(products);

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
                .Include(x => x.Tax)
                .FirstOrDefaultAsync(x =>
                    x.ProductId == id &&
                    x.CorporationId == user.CorporationId);

            if (model == null)
            {
                return Fail<Product>(nameof(Resource.Generic_IdNotFound));
            }

            model.ImageFullPath1 = await GetImageUrlAsync(model.Imagen1);
            model.ImageFullPath2 = await GetImageUrlAsync(model.Imagen2);

            return Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Product>(exception);
        }
    }

    //El porcentaje de ganancia sale siempre del costo y los precios que se guardan
    private static void SetGains(Product product)
    {
        product.Gain1 = ProfitMargin.Percent(product.Cost, product.Price);
        product.Gain2 = ProfitMargin.Percent(product.Cost, product.Price2);
        product.Gain3 = ProfitMargin.Percent(product.Cost, product.Price3);
    }

    public async Task<ActionResponse<Product>> AddAsync(Product model, string username)
    {
        //Solo las fotos subidas en esta llamada: si algo falla se borran
        List<string> uploaded = [];

        try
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
            SetGains(model);

            model.Imagen1 = null;
            model.Imagen2 = null;

            if (!string.IsNullOrWhiteSpace(model.ImgBase64_1))
            {
                model.Imagen1 = await SaveImageAsync(model.ImgBase64_1, null);
                uploaded.Add(model.Imagen1);
            }

            if (!string.IsNullOrWhiteSpace(model.ImgBase64_2))
            {
                model.Imagen2 = await SaveImageAsync(model.ImgBase64_2, null);
                uploaded.Add(model.Imagen2);
            }

            await _transaction.BeginTransactionAsync();
            _context.Products.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            await RemoveImagesAsync(uploaded);
            return await _errors.HandleErrorAsync<Product>(exception);
        }
    }

    public async Task<ActionResponse<Product>> UpdateAsync(Product model, string username)
    {
        //Fotos nuevas (no las que se reemplazan): si algo falla se borran
        List<string> uploaded = [];

        try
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

            await _transaction.BeginTransactionAsync();
            current.ProductCategoryId = model.ProductCategoryId;
            current.Name = model.Name.Trim();
            current.Description = string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim();
            current.Cost = model.Cost;
            current.Price = model.Price;
            current.Price2 = model.Price2;
            current.Price3 = model.Price3;
            SetGains(current);
            current.TaxId = model.TaxId;
            current.Active = model.Active;

            if (!string.IsNullOrWhiteSpace(model.ImgBase64_1))
            {
                bool isNew = current.Imagen1 == null;
                current.Imagen1 = await SaveImageAsync(model.ImgBase64_1, current.Imagen1);
                if (isNew) uploaded.Add(current.Imagen1);
            }

            if (!string.IsNullOrWhiteSpace(model.ImgBase64_2))
            {
                bool isNew = current.Imagen2 == null;
                current.Imagen2 = await SaveImageAsync(model.ImgBase64_2, current.Imagen2);
                if (isNew) uploaded.Add(current.Imagen2);
            }

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            await RemoveImagesAsync(uploaded);
            return await _errors.HandleErrorAsync<Product>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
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

            await _transaction.BeginTransactionAsync();
            _context.Products.Remove(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            await RemoveImagesAsync([model.Imagen1, model.Imagen2]);

            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    //Limpieza de fotos: un fallo aqui deja un archivo suelto, nunca datos a medias
    private async Task RemoveImagesAsync(IEnumerable<string?> names)
    {
        foreach (string? name in names)
        {
            try
            {
                await RemoveImageAsync(name);
            }
            catch (Exception exception)
            {
                await _errors.HandleErrorAsync<bool>(exception);
            }
        }
    }

    private async Task SetImageUrlsAsync(IEnumerable<Product> products)
    {
        foreach (var product in products)
        {
            product.ImageFullPath1 = await GetImageUrlAsync(product.Imagen1);
            product.ImageFullPath2 = await GetImageUrlAsync(product.Imagen2);
        }
    }

    private async Task<string> SaveImageAsync(string base64, string? currentName)
    {
        string name = currentName ?? $"{Guid.NewGuid()}.jpg";
        return await _files.SaveImageAsync(Convert.FromBase64String(base64), name, _images.ImgProduct);
    }

    private async Task RemoveImageAsync(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await _files.RemoveFileAsync(_images.ImgProduct, name);
        }
    }

    private async Task<string> GetImageUrlAsync(string? name)
    {
        return string.IsNullOrWhiteSpace(name)
            ? _images.ImgNoImage
            : await _files.GetBlobSasUrlAsync(name, _images.ImgProduct, TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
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
