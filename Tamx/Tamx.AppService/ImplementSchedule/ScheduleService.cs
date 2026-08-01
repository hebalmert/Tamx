using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfaceSchedule;
using Tamx.Domain.EntitiesSchedule;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.xLanguage.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementSchedule;

public class ScheduleService : IScheduleService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public ScheduleService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> GetTechnicianOptionsAsync(
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return new ActionResponse<IEnumerable<GuidItemModel>>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

            Guid? loggedTechnicianId = await _context.Technicians
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.UserName == user.UserName)
                .Select(item => (Guid?)item.TechnicianId)
                .FirstOrDefaultAsync();
            var query = _context.Technicians
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.Active);

            if (loggedTechnicianId.HasValue)
            {
                query = query.Where(item =>
                    item.TechnicianId == loggedTechnicianId.Value);
            }

            var technicians = await query
                .OrderBy(item => item.FirstName)
                .ThenBy(item => item.LastName)
                .Select(item => new GuidItemModel
                {
                    Value = item.TechnicianId,
                    Name = item.FirstName + " " + item.LastName
                })
                .ToListAsync();

            technicians.Insert(0, new GuidItemModel
            {
                Value = Guid.Empty,
                Name = _localizer[nameof(Resource.Select_Technician)]
            });

            return new ActionResponse<IEnumerable<GuidItemModel>>
            {
                WasSuccess = true,
                Result = technicians
            };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetWorkOrdersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail(nameof(Resource.Generic_AuthIdFail));
            }

            var events = await _context.WorkOrderSchedules
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.DateFromUtc < toUtc
                    && item.DateEndUtc >= fromUtc)
                .OrderBy(item => item.DateEndUtc)
                .Select(item => new ScheduleEventDTO
                {
                    Id = item.WorkOrderScheduleId,
                    SourceId = item.WorkOrderId,
                    Title = item.Title,
                    StartUtc = item.DateFromUtc,
                    EndUtc = item.DateEndUtc,
                    Status = item.Status.ToString(),
                    Color = GetWorkOrderColor(item.Status)
                })
                .ToListAsync();

            return Success(events);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ScheduleEventDTO>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetClientWorkOrdersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail(nameof(Resource.Generic_AuthIdFail));
            }

            Guid? clientId = await _context.Clients
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.Active
                    && item.UserName == user.UserName)
                .Select(item => (Guid?)item.ClientId)
                .FirstOrDefaultAsync();

            if (!clientId.HasValue)
            {
                return Fail(nameof(Resource.Generic_AuthIdFail));
            }

            var events = await _context.WorkOrderSchedules
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.WorkOrder!.ClientId == clientId.Value
                    && item.DateFromUtc < toUtc
                    && item.DateEndUtc >= fromUtc)
                .OrderBy(item => item.DateEndUtc)
                .Select(item => new ScheduleEventDTO
                {
                    Id = item.WorkOrderScheduleId,
                    SourceId = item.WorkOrderId,
                    Title = item.Title,
                    StartUtc = item.DateFromUtc,
                    EndUtc = item.DateEndUtc,
                    Status = item.Status.ToString(),
                    Color = GetWorkOrderColor(item.Status)
                })
                .ToListAsync();

            return Success(events);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ScheduleEventDTO>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetTechniciansAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? technicianId,
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return Fail(nameof(Resource.Generic_AuthIdFail));
            }

            Guid? loggedTechnicianId = await _context.Technicians
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.UserName == user.UserName)
                .Select(item => (Guid?)item.TechnicianId)
                .FirstOrDefaultAsync();
            Guid? filterTechnicianId = loggedTechnicianId ?? technicianId;

            var query = _context.TechnicianSchedules
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.DateFromUtc < toUtc
                    && item.DateEndUtc >= fromUtc);

            if (filterTechnicianId.HasValue)
            {
                query = query.Where(item =>
                    item.TechnicianId == filterTechnicianId.Value);
            }

            if (loggedTechnicianId.HasValue)
            {
                query = query.Where(item =>
                    item.WorkOrderDetail!.WorkOrder!.Status != WorkOrderStatus.Draft
                    && item.WorkOrderDetail.WorkOrder.Status != WorkOrderStatus.Received
                    && item.WorkOrderDetail.WorkOrder.Status != WorkOrderStatus.Cancelled);
            }

            var events = await query
                .OrderBy(item => item.DateEndUtc)
                .Select(item => new ScheduleEventDTO
                {
                    Id = item.TechnicianScheduleId,
                    SourceId = item.WorkOrderDetailId,
                    Title = item.Title,
                    StartUtc = item.DateFromUtc,
                    EndUtc = item.DateEndUtc,
                    Status = item.Status.ToString(),
                    Color = GetTechnicianColor(item.Status)
                })
                .ToListAsync();

            return Success(events);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ScheduleEventDTO>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetail>> GetTechnicianTaskAsync(
        Guid workOrderDetailId,
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return new ActionResponse<WorkOrderDetail>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

            Guid? loggedTechnicianId = await _context.Technicians
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.UserName == user.UserName)
                .Select(item => (Guid?)item.TechnicianId)
                .FirstOrDefaultAsync();

            var query = _context.WorkOrderDetails
                .AsNoTracking()
                .Include(item => item.ServiceClient)
                .Include(item => item.Product)
                .Include(item => item.ShadeOption)
                .Include(item => item.Technician)
                .Include(item => item.Teeth)
                .Include(item => item.WorkOrder)
                    .ThenInclude(item => item!.Client)
                .Include(item => item.WorkOrder)
                    .ThenInclude(item => item!.Vehicle)
                .Where(item =>
                    item.WorkOrderDetailId == workOrderDetailId
                    && item.CorporationId == user.CorporationId);

            if (loggedTechnicianId.HasValue)
            {
                query = query.Where(item =>
                    item.TechnicianId == loggedTechnicianId.Value);
            }

            WorkOrderDetail? task = await query.FirstOrDefaultAsync();

            return task == null
                ? new ActionResponse<WorkOrderDetail>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                }
                : new ActionResponse<WorkOrderDetail>
                {
                    WasSuccess = true,
                    Result = task
                };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<WorkOrderDetail>(exception);
        }
    }

    private ActionResponse<IEnumerable<ScheduleEventDTO>> Fail(string resourceKey)
    {
        return new ActionResponse<IEnumerable<ScheduleEventDTO>>
        {
            WasSuccess = false,
            Message = _localizer[resourceKey]
        };
    }

    private static ActionResponse<IEnumerable<ScheduleEventDTO>> Success(
        IEnumerable<ScheduleEventDTO> events)
    {
        return new ActionResponse<IEnumerable<ScheduleEventDTO>>
        {
            WasSuccess = true,
            Result = events
        };
    }

    private static string GetWorkOrderColor(WorkOrderStatus status)
    {
        return status switch
        {
            WorkOrderStatus.Draft => "#6c757d",
            WorkOrderStatus.Received => "#f59e0b",
            WorkOrderStatus.Testing => "#06b6d4",
            WorkOrderStatus.InProgress => "#2563eb",
            WorkOrderStatus.Done => "#198754",
            WorkOrderStatus.Cancelled => "#212529",
            _ => "#6c757d"
        };
    }

    private static string GetTechnicianColor(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "#f59e0b",
            WorkOrderDetailStatus.InProgress => "#2563eb",
            WorkOrderDetailStatus.Testing => "#7c3aed",
            WorkOrderDetailStatus.Done => "#198754",
            _ => "#6c757d"
        };
    }
}
