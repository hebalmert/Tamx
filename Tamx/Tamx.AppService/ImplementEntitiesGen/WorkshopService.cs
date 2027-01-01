using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppService.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesGenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementEntitiesGen;

public class WorkshopService : IWorkshopService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _http;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IWorkshopContext _workshops;
    private readonly IPlanLimitService _limits;

    public WorkshopService(
        DataContext context,
        IHttpContextAccessor http,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IWorkshopContext workshops,
        IPlanLimitService limits)
    {
        _context = context;
        _http = http;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _workshops = workshops;
        _limits = limits;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            List<GuidItemModel> list = await ActiveAsync(user.CorporationId!.Value);
            list.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_Workshop)] });

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<WorkshopListDTO>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<WorkshopListDTO>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.Workshops
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(x => x.Name.Contains(filter) || x.Address!.Contains(filter));
            }

            await _http.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<WorkshopListDTO> result = await query
                .OrderBy(x => x.Name)
                .Paginate(pagination)
                .Select(x => new WorkshopListDTO
                {
                    WorkshopId = x.WorkshopId,
                    Name = x.Name,
                    Address = x.Address,
                    Phone = (x.CodeCountry + " " + x.CodeNumber + " " + x.PhoneNumber).Trim(),
                    Warehouses = _context.ProductStorages
                        .Where(storage => storage.WorkshopId == x.WorkshopId)
                        .OrderBy(storage => storage.StorageName)
                        .Select(storage => storage.StorageName)
                        .ToList(),
                    People = _context.Usuarios.Count(item => item.WorkshopId == x.WorkshopId)
                        + _context.Technicians.Count(item => item.WorkshopId == x.WorkshopId),
                    Active = x.Active
                })
                .ToListAsync();

            return Success<IEnumerable<WorkshopListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkshopListDTO>>(exception);
        }
    }

    public async Task<ActionResponse<Workshop>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<Workshop>(nameof(Resource.Generic_AuthIdFail));

            Workshop? model = await _context.Workshops
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.WorkshopId == id && x.CorporationId == user.CorporationId);

            return model == null
                ? Fail<Workshop>(nameof(Resource.Generic_IdNotFound))
                : Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Workshop>(exception);
        }
    }

    public async Task<ActionResponse<Workshop>> AddAsync(Workshop model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Workshop>(nameof(Resource.Generic_AuthIdFail));

            string? error = Validate(model);
            if (error != null) return await FailRollbackAsync<Workshop>(error);

            if (model.Active && await _limits.WorkshopsFullAsync(user.CorporationId!.Value))
            {
                return await FailRollbackAsync<Workshop>(nameof(Resource.Plan_WorkshopLimitReached));
            }

            model.WorkshopId = Guid.Empty;
            model.Name = model.Name.Trim();
            model.CorporationId = user.CorporationId!.Value;
            model.Corporation = null;
            model.DateCreated = DateTime.UtcNow;

            _context.Workshops.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Workshop>(exception);
        }
    }

    public async Task<ActionResponse<Workshop>> UpdateAsync(Workshop model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Workshop>(nameof(Resource.Generic_AuthIdFail));

            string? error = Validate(model);
            if (error != null) return await FailRollbackAsync<Workshop>(error);

            Workshop? current = await _context.Workshops
                .FirstOrDefaultAsync(x => x.WorkshopId == model.WorkshopId && x.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<Workshop>(nameof(Resource.Generic_IdNotFound));

            //Siempre debe quedar un taller activo
            if (!model.Active && !await HasOtherActiveAsync(current))
            {
                return await FailRollbackAsync<Workshop>(nameof(Resource.Workshop_Last));
            }

            //Reactivar tambien ocupa cupo
            if (model.Active && !current.Active && await _limits.WorkshopsFullAsync(current.CorporationId))
            {
                return await FailRollbackAsync<Workshop>(nameof(Resource.Plan_WorkshopLimitReached));
            }

            current.Name = model.Name.Trim();
            current.Address = model.Address;
            current.CodeCountry = model.CodeCountry;
            current.CodeNumber = model.CodeNumber;
            current.PhoneNumber = model.PhoneNumber;
            current.Active = model.Active;
            current.Bays = model.Bays;
            current.DayFrom = model.DayFrom;
            current.DayTo = model.DayTo;
            current.OpenTime = model.OpenTime;
            current.CloseTime = model.CloseTime;
            current.TimeZoneId = model.TimeZoneId;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Workshop>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<bool>(nameof(Resource.Generic_AuthIdFail));

            Workshop? current = await _context.Workshops
                .FirstOrDefaultAsync(x => x.WorkshopId == id && x.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<bool>(nameof(Resource.Generic_IdNotFound));

            bool inUse = await _context.ProductStorages.AnyAsync(x => x.WorkshopId == id)
                || await _context.Usuarios.AnyAsync(x => x.WorkshopId == id)
                || await _context.Technicians.AnyAsync(x => x.WorkshopId == id)
                || await _context.WorkOrders.AnyAsync(x => x.WorkshopId == id);
            if (inUse) return await FailRollbackAsync<bool>(nameof(Resource.Workshop_InUse));
            if (!await HasOtherActiveAsync(current)) return await FailRollbackAsync<bool>(nameof(Resource.Workshop_Last));

            _context.Workshops.Remove(current);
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

    public async Task<ActionResponse<WorkshopSessionDTO>> GetSessionAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<WorkshopSessionDTO>(nameof(Resource.Generic_AuthIdFail));

            bool canChange = _http.HttpContext?.User.IsInRole("Administrator") == true;
            Guid current = await _workshops.CurrentIdAsync(user) ?? Guid.Empty;

            List<GuidItemModel> list = await ActiveAsync(user.CorporationId!.Value);
            if (!canChange) list = list.Where(x => x.Value == current).ToList();

            return Success(new WorkshopSessionDTO { CurrentId = current, CanChange = canChange, Workshops = list });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkshopSessionDTO>(exception);
        }
    }

    public async Task<ActionResponse<bool>> SetCurrentAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

            bool exists = await _context.Workshops.AnyAsync(x => x.WorkshopId == id && x.CorporationId == user.CorporationId && x.Active);
            if (!exists) return Fail<bool>(nameof(Resource.Generic_IdNotFound));

            user.WorkshopId = id;
            var result = await _users.UpdateUserAsync(user);

            return result.Succeeded ? Success(true) : Fail<bool>(nameof(Resource.Generic_InvalidModel));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private static string? Validate(Workshop model)
    {
        if (string.IsNullOrWhiteSpace(model.Name)) return nameof(Resource.Workshop_Required);

        if (model.Bays < 1) return nameof(Resource.Workshop_BadBays);
        if (model.CloseTime <= model.OpenTime) return nameof(Resource.Workshop_BadHours);

        return PhoneParts.IsComplete(model.CodeCountry, model.CodeNumber, model.PhoneNumber)
            ? null
            : nameof(Resource.Validation_PhoneParts);
    }

    private Task<bool> HasOtherActiveAsync(Workshop current)
    {
        return _context.Workshops.AnyAsync(x =>
            x.CorporationId == current.CorporationId && x.Active && x.WorkshopId != current.WorkshopId);
    }

    private Task<List<GuidItemModel>> ActiveAsync(int corporationId)
    {
        return _context.Workshops
            .AsNoTracking()
            .Where(x => x.CorporationId == corporationId && x.Active)
            .OrderBy(x => x.Name)
            .Select(x => new GuidItemModel { Value = x.WorkshopId, Name = x.Name })
            .ToListAsync();
    }

    private async Task<ActionResponse<T>> FailRollbackAsync<T>(string key)
    {
        await _transaction.RollbackTransactionAsync();
        return Fail<T>(key);
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private ActionResponse<T> Fail<T>(string key) => new() { WasSuccess = false, Message = _localizer[key] };
}
