using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppService.InterfacesBilling;
using Tamx.AppService.InterfaceSchedule;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.Domain.EntitiesBilling;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesDent;

public class WorkOrderService : IWorkOrderService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IEnumMultilLanguageService _enumMultilLanguage;
    private readonly IScheduleSyncService _scheduleSync;
    private readonly IBillingService _billingService;
    private readonly IRegisterService _registerService;

    public WorkOrderService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IEnumMultilLanguageService enumMultilLanguage,
        IScheduleSyncService scheduleSync,
        IBillingService billingService,
        IRegisterService registerService)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _enumMultilLanguage = enumMultilLanguage;
        _scheduleSync = scheduleSync;
        _billingService = billingService;
        _registerService = registerService;
    }

    public async Task<ActionResponse<IEnumerable<WorkOrder>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<WorkOrder>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.WorkOrders
                .AsNoTracking()
                .Include(x => x.Client)
                .Include(x => x.Vehicle)
                .Where(x => x.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(x =>
                    x.WorkOrderNumber.ToString().Contains(filter)
                    || x.Client!.BusinessName!.Contains(filter)
                    || x.Vehicle!.Plate.Contains(filter)
                    || x.Vehicle.Brand.Contains(filter)
                    || x.Vehicle.Model.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var result = await query
                .OrderByDescending(x => x.WorkOrderNumber)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<WorkOrder>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrder>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrder>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<WorkOrder>(nameof(Resource.Generic_AuthIdFail));
            }

            var model = await _context.WorkOrders
                .AsNoTracking()
                .Include(x => x.Client)
                .Include(x => x.Vehicle)
                .Include(x => x.Details!)
                    .ThenInclude(x => x.ServiceClient)
                .Include(x => x.History)
                .FirstOrDefaultAsync(x =>
                    x.WorkOrderId == id
                    && x.CorporationId == user.CorporationId);

            return model == null
                ? Fail<WorkOrder>(nameof(Resource.Generic_IdNotFound))
                : Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrder>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderFormDataDTO>> GetFormDataAsync(
        string username,
        Guid? id = null)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<WorkOrderFormDataDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            int corporationId = user.CorporationId!.Value;
            var current = id.HasValue
                ? await _context.WorkOrders
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.WorkOrderId == id
                        && x.CorporationId == corporationId)
                : null;
            Guid currentClientId = current?.ClientId ?? Guid.Empty;
            Guid currentVehicleId = current?.VehicleId ?? Guid.Empty;

            var clients = await _context.Clients
                .AsNoTracking()
                .Where(x =>
                    x.CorporationId == corporationId
                    && (x.Active || x.ClientId == currentClientId))
                .OrderBy(x => x.BusinessName)
                .Select(x => new GuidItemModel
                {
                    Value = x.ClientId,
                    Name = string.IsNullOrEmpty(x.BusinessName)
                        ? x.FirstName + " " + x.LastName
                        : x.BusinessName
                })
                .ToListAsync();

            var vehicles = await _context.Vehicles
                .AsNoTracking()
                .Where(x =>
                    x.CorporationId == corporationId
                    && (x.Active || x.VehicleId == currentVehicleId))
                .OrderBy(x => x.Plate)
                .Select(x => new GuidItemModel
                {
                    Value = x.VehicleId,
                    Name = x.Plate + " - " + x.Brand + " " + x.Model
                })
                .ToListAsync();

            if (!id.HasValue)
            {
                clients.Insert(0, CreateEmptyGuidItem(nameof(Resource.Select_Client)));
                vehicles.Insert(0, CreateEmptyGuidItem("Seleccione un vehiculo"));
            }

            var result = new WorkOrderFormDataDTO
            {
                Clients = clients,
                Vehicles = vehicles,
                Priorities = _enumMultilLanguage.GetEnumSelectList<WorkOrderPriority>(
                    id.HasValue ? null : nameof(Resource.Select_Priority)),
                Statuses = _enumMultilLanguage.GetEnumSelectList<WorkOrderStatus>(
                    id.HasValue ? null : nameof(Resource.Select_Status))
            };

            return Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrderFormDataDTO>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrder>> AddAsync(WorkOrder model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_AuthIdFail));
        }

        var validation = await PrepareAsync(model, user.CorporationId!.Value);

        if (!validation.WasSuccess)
        {
            return validation;
        }

        // Regla (InfoTaller): un vehiculo solo puede tener UNA orden abierta a la vez.
        // Abierta = cualquier estado que no sea Done ni Cancelled.
        bool hasOpenOrder = await _context.WorkOrders.AnyAsync(item =>
            item.CorporationId == user.CorporationId
            && item.VehicleId == model.VehicleId
            && item.Status != WorkOrderStatus.Done
            && item.Status != WorkOrderStatus.Cancelled);
        if (hasOpenOrder)
        {
            return new ActionResponse<WorkOrder>
            {
                WasSuccess = false,
                Message = "El vehiculo ya tiene una orden de trabajo abierta. Cierrela o cancelela antes de crear otra."
            };
        }

        model.WorkOrderId = Guid.Empty;
        model.DateCreated = DateTime.UtcNow;
        model.UserId = user.Id;
        model.RegisterByName = $"{user.FirstName} {user.LastName}".Trim();
        model.Status = WorkOrderStatus.Draft;
        model.CorporationId = user.CorporationId.Value;
        model.History =
        [
            CreateHistory(
                model,
                user,
                WorkOrderStatus.Draft,
                _localizer[nameof(Resource.WorkOrder_HistoryCreated)])
        ];

        try
        {
            await _transaction.BeginTransactionAsync();
            model.WorkOrderNumber = await _registerService.GetNextNumberAsync(
                RegisterNumberType.WorkOrder,
                user.CorporationId.Value);

            _context.WorkOrders.Add(model);
            await _transaction.SaveChangesAsync();
            await _scheduleSync.SyncWorkOrderAsync(model.WorkOrderId, user);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrder>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<IntItemModel>>> GetStatusOptionsAsync(
        Guid id,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            WorkOrder? order = user == null
                ? null
                : await _context.WorkOrders
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item =>
                        item.WorkOrderId == id
                        && item.CorporationId == user.CorporationId);

            if (order == null)
            {
                return Fail<IEnumerable<IntItemModel>>(
                    nameof(Resource.Generic_IdNotFound));
            }

            var options = _enumMultilLanguage
                .GetEnumSelectList<WorkOrderStatus>()
                .Where(item =>
                    (WorkOrderStatus)item.Value == order.Status
                    || IsValidStatusTransition(
                        order.Status,
                        (WorkOrderStatus)item.Value))
                .ToList();

            return Success<IEnumerable<IntItemModel>>(options);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<IntItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderHistory>>> GetHistoryAsync(
        Guid id,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<WorkOrderHistory>>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            bool orderExists = await _context.WorkOrders.AnyAsync(item =>
                item.WorkOrderId == id
                && item.CorporationId == user.CorporationId);

            if (!orderExists)
            {
                return Fail<IEnumerable<WorkOrderHistory>>(
                    nameof(Resource.Generic_IdNotFound));
            }

            var history = await _context.WorkOrderHistories
                .AsNoTracking()
                .Where(item =>
                    item.WorkOrderId == id
                    && item.CorporationId == user.CorporationId)
                .OrderByDescending(item => item.DateCreated)
                .ToListAsync();

            return Success<IEnumerable<WorkOrderHistory>>(history);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderHistory>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrder>> UpdateAsync(WorkOrder model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_AuthIdFail));
        }

        var current = await _context.WorkOrders
            .Include(x => x.Details!)
            .FirstOrDefaultAsync(x =>
                x.WorkOrderId == model.WorkOrderId
                && x.CorporationId == user.CorporationId);

        if (current == null)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_IdNotFound));
        }

        if (current.Status is WorkOrderStatus.Done or WorkOrderStatus.Cancelled)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_InvalidModel));
        }

        var validation = await PrepareAsync(model, user.CorporationId!.Value);

        if (!validation.WasSuccess)
        {
            return validation;
        }

        current.ClientId = model.ClientId;
        current.VehicleId = model.VehicleId;
        current.Priority = model.Priority;
        current.DueDate = model.DueDate;
        current.Notes = model.Notes;

        try
        {
            await _scheduleSync.SyncWorkOrderAsync(current.WorkOrderId, user);
            await _scheduleSync.SyncWorkOrderDetailsAsync(current.WorkOrderId, user);
            await _transaction.SaveChangesAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrder>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);
        var model = user == null
            ? null
            : await _context.WorkOrders.FirstOrDefaultAsync(x =>
                x.WorkOrderId == id
                && x.CorporationId == user.CorporationId);

        if (model == null)
        {
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));
        }

        if (model.Status is WorkOrderStatus.Done or WorkOrderStatus.Cancelled)
        {
            return Fail<bool>(nameof(Resource.Generic_InvalidModel));
        }

        bool hasDetails = await _context.WorkOrderDetails.AnyAsync(item =>
            item.WorkOrderId == model.WorkOrderId
            && item.CorporationId == model.CorporationId);

        if (hasDetails)
        {
            return Fail<bool>(nameof(Resource.WorkOrder_DeleteHasDetails));
        }

        try
        {
            _context.WorkOrders.Remove(model);
            await _transaction.SaveChangesAsync();
            return Success(true);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrder>> ReceiveAsync(Guid id, string username)
    {
        User? user = await GetCorporateUserAsync(username);
        var model = user == null
            ? null
            : await _context.WorkOrders
                .Include(item => item.Details)
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderId == id
                    && item.CorporationId == user.CorporationId);

        if (model == null || user == null)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_IdNotFound));
        }

        if (model.Status != WorkOrderStatus.Draft
            || model.Details == null
            || model.Details.Count == 0)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_InvalidModel));
        }

        model.Status = WorkOrderStatus.Received;
        _context.WorkOrderHistories.Add(
            CreateHistory(
                model,
                user,
                WorkOrderStatus.Received,
                _localizer[nameof(Resource.WorkOrder_HistoryReceived)]));

        try
        {
            await _scheduleSync.SyncWorkOrderAsync(model.WorkOrderId, user);
            await _transaction.SaveChangesAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrder>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrder>> ChangeStatusAsync(
        WorkOrderStatusUpdateDTO model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);
        WorkOrder? order = user == null
            ? null
            : await _context.WorkOrders
                .Include(item => item.Details)
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderId == model.WorkOrderId
                    && item.CorporationId == user.CorporationId);

        if (order == null || user == null)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_IdNotFound));
        }

        if (order.Status == model.Status)
        {
            return Success(order);
        }

        if (model.Status == WorkOrderStatus.Done
            && (order.Details == null
                || order.Details.Count == 0
                || order.Details.Any(item =>
                    item.Status != WorkOrderDetailStatus.Done)))
        {
            return Fail<WorkOrder>(_localizer["WorkOrder_DoneRequiresDoneDetails"]);
        }

        if (string.IsNullOrWhiteSpace(model.Comment))
        {
            return Fail<WorkOrder>("Status_CommentRequired");
        }

        if (!IsValidStatusTransition(order.Status, model.Status))
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_InvalidModel));
        }

        if (model.Status is WorkOrderStatus.InProgress or WorkOrderStatus.Testing)
        {
            bool hasUnassignedDetails = await _context.WorkOrderDetails.AnyAsync(item =>
                item.WorkOrderId == order.WorkOrderId
                && !item.TechnicianId.HasValue);

            if (hasUnassignedDetails)
            {
                return Fail<WorkOrder>(nameof(Resource.WorkOrder_AssignAllTechnicians));
            }
        }

        order.Status = model.Status;
        order.CompletedDate = model.Status == WorkOrderStatus.Done
            ? DateTime.UtcNow
            : null;
        _context.WorkOrderHistories.Add(
            CreateHistory(
                order,
                user,
                model.Status,
                model.Comment.Trim()));

        try
        {
            await _transaction.BeginTransactionAsync();

            if (model.Status == WorkOrderStatus.Done)
            {
                ActionResponse<Sell> billingResponse =
                    await _billingService.CreateFromWorkOrderAsync(order, user);

                if (!billingResponse.WasSuccess)
                {
                    await _transaction.RollbackTransactionAsync();
                    return new ActionResponse<WorkOrder>
                    {
                        WasSuccess = false,
                        Message = billingResponse.Message
                    };
                }
            }

            await _scheduleSync.SyncWorkOrderAsync(order.WorkOrderId, user);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(order);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrder>(exception);
        }
    }

    private async Task<ActionResponse<WorkOrder>> PrepareAsync(WorkOrder model, int corporationId)
    {
        if (model.ClientId == Guid.Empty
            || model.VehicleId == Guid.Empty
            || model.DueDate == default
            || !Enum.IsDefined(model.Priority))
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_InvalidModel));
        }

        bool peopleExist = await _context.Clients.AnyAsync(x =>
                x.ClientId == model.ClientId && x.CorporationId == corporationId)
            && await _context.Vehicles.AnyAsync(x =>
                x.VehicleId == model.VehicleId && x.CorporationId == corporationId);

        if (!peopleExist)
        {
            return Fail<WorkOrder>(nameof(Resource.Generic_IdNotFound));
        }

        model.CorporationId = corporationId;
        return Success(model);
    }

    private GuidItemModel CreateEmptyGuidItem(string resourceKey)
    {
        return new GuidItemModel
        {
            Value = Guid.Empty,
            Name = _localizer[resourceKey]
        };
    }

    private static bool IsValidStatusTransition(
        WorkOrderStatus current,
        WorkOrderStatus next)
    {
        return current switch
        {
            WorkOrderStatus.Draft => next is
                WorkOrderStatus.Received or
                WorkOrderStatus.Cancelled,
            WorkOrderStatus.Received => next is
                WorkOrderStatus.InProgress or
                WorkOrderStatus.Cancelled,
            WorkOrderStatus.InProgress => next is
                WorkOrderStatus.Testing or
                WorkOrderStatus.Done or
                WorkOrderStatus.Cancelled,
            WorkOrderStatus.Testing => next is
                WorkOrderStatus.InProgress or
                WorkOrderStatus.Done or
                WorkOrderStatus.Cancelled,
            WorkOrderStatus.Done => false,
            WorkOrderStatus.Cancelled => false,
            _ => false
        };
    }

    private static WorkOrderHistory CreateHistory(
        WorkOrder order,
        User user,
        WorkOrderStatus status,
        string? comment)
    {
        return new WorkOrderHistory
        {
            WorkOrderId = order.WorkOrderId,
            Status = status,
            Comment = comment,
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        };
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
