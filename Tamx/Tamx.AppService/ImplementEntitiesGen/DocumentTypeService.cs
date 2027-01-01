using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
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

namespace Tamx.AppService.ImplementEntitiesGen;

public class DocumentTypeService : IDocumentTypeService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public DocumentTypeService(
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
            User? user = await GetCorporateUserAsync(username);
            if (user == null)
            {
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            }

            List<GuidItemModel> result = await _context.DocumentTypes
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId && x.Active)
                .OrderBy(x => x.DocumentName)
                .Select(x => new GuidItemModel
                {
                    Value = x.DocumentTypeId,
                    Name = x.DocumentName
                })
                .ToListAsync();

            result.Insert(0, new GuidItemModel
            {
                Value = Guid.Empty,
                Name = _localizer[nameof(Resource.Select_DocumentType)]
            });

            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<DocumentType>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            if (user == null)
            {
                return Fail<IEnumerable<DocumentType>>(nameof(Resource.Generic_AuthIdFail));
            }

            IQueryable<DocumentType> query = _context.DocumentTypes
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(x =>
                    EF.Functions.Like(x.DocumentName, $"%{filter}%") ||
                    EF.Functions.Like(x.Description ?? string.Empty, $"%{filter}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            IEnumerable<DocumentType> result = await query
                .OrderBy(x => x.DocumentName)
                .Paginate(pagination)
                .ToListAsync();

            return Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<DocumentType>>(exception);
        }
    }

    public async Task<ActionResponse<DocumentType>> GetAsync(Guid id, string username)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return Fail<DocumentType>(nameof(Resource.Generic_InvalidId));
            }

            User? user = await GetCorporateUserAsync(username);
            if (user == null)
            {
                return Fail<DocumentType>(nameof(Resource.Generic_AuthIdFail));
            }

            DocumentType? model = await _context.DocumentTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.DocumentTypeId == id &&
                    x.CorporationId == user.CorporationId);

            return model == null
                ? Fail<DocumentType>(nameof(Resource.Generic_IdNotFound))
                : Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<DocumentType>(exception);
        }
    }

    public async Task<ActionResponse<DocumentType>> AddAsync(DocumentType model, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            if (user?.CorporationId is not int corporationId)
            {
                return Fail<DocumentType>(nameof(Resource.Generic_AuthIdFail));
            }

            if (string.IsNullOrWhiteSpace(model.DocumentName))
            {
                return Fail<DocumentType>(nameof(Resource.Generic_InvalidModel));
            }

            string documentName = model.DocumentName.Trim();
            if (await NameExistsAsync(documentName, corporationId, null))
            {
                return Fail<DocumentType>(nameof(Resource.Db_Duplicate));
            }

            await _transaction.BeginTransactionAsync();
            model.DocumentTypeId = Guid.Empty;
            model.DocumentName = documentName;
            model.Description = NormalizeDescription(model.Description);
            model.CorporationId = corporationId;

            _context.DocumentTypes.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<DocumentType>(exception);
        }
    }

    public async Task<ActionResponse<DocumentType>> UpdateAsync(DocumentType model, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            if (user?.CorporationId is not int corporationId)
            {
                return Fail<DocumentType>(nameof(Resource.Generic_AuthIdFail));
            }

            if (model.DocumentTypeId == Guid.Empty || string.IsNullOrWhiteSpace(model.DocumentName))
            {
                return Fail<DocumentType>(nameof(Resource.Generic_InvalidModel));
            }

            DocumentType? current = await _context.DocumentTypes.FirstOrDefaultAsync(x =>
                x.DocumentTypeId == model.DocumentTypeId &&
                x.CorporationId == corporationId);

            if (current == null)
            {
                return Fail<DocumentType>(nameof(Resource.Generic_IdNotFound));
            }

            string documentName = model.DocumentName.Trim();
            if (await NameExistsAsync(documentName, corporationId, model.DocumentTypeId))
            {
                return Fail<DocumentType>(nameof(Resource.Db_Duplicate));
            }

            await _transaction.BeginTransactionAsync();
            current.DocumentName = documentName;
            current.Description = NormalizeDescription(model.Description);
            current.Active = model.Active;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<DocumentType>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            if (user?.CorporationId is not int corporationId)
            {
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            }

            DocumentType? model = await _context.DocumentTypes.FirstOrDefaultAsync(x =>
                x.DocumentTypeId == id &&
                x.CorporationId == corporationId);

            if (model == null)
            {
                return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            }

            if (await _context.Clients.AnyAsync(x => x.DocumentTypeId == id))
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = "No se puede eliminar un tipo de documento que está asignado a clientes."
                };
            }

            await _transaction.BeginTransactionAsync();
            _context.DocumentTypes.Remove(model);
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
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private Task<bool> NameExistsAsync(string documentName, int corporationId, Guid? currentId)
    {
        return _context.DocumentTypes.AnyAsync(x =>
            x.CorporationId == corporationId &&
            x.DocumentName == documentName &&
            (!currentId.HasValue || x.DocumentTypeId != currentId));
    }

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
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
