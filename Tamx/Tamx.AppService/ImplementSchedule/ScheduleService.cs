using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.ImplementEntitiesSoft;
using Tamx.AppService.InterfaceSchedule;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.EntitiesSchedule;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesSoft;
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
    private readonly IWorkshopContext _workshops;

    public ScheduleService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IWorkshopContext workshops)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _workshops = workshops;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> GetTechnicianOptionsAsync(
        string username,
        bool all = false)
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

            if (!loggedTechnicianId.HasValue && await IsTechnicianAsync(user))
            {
                return new ActionResponse<IEnumerable<GuidItemModel>>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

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
                Name = _localizer[all ? nameof(Resource.Select_AllTechnicians) : nameof(Resource.Select_Technician)]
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

            //El calendario muestra el taller sobre el que se esta trabajando
            Guid? workshopId = await _workshops.CurrentIdAsync(user);

            var events = await _context.WorkOrderSchedules
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && item.DateFromUtc < toUtc
                    && item.Status != WorkOrderStatus.Draft
                    && item.DateEndUtc >= fromUtc)
                .Where(item => workshopId == null || item.WorkOrder!.WorkshopId == workshopId)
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

            var workshops = await _context.Workshops
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.Active)
                .OrderBy(item => item.DateCreated)
                .ToListAsync();

            // Ordenes en las que se trabaja o ya terminadas. De otros clientes solo se cuenta el puesto.
            var orders = await _context.WorkOrders
                .AsNoTracking()
                .Include(item => item.Vehicle)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.ServiceClient)
                .AsSplitQuery()
                .Where(item =>
                    item.CorporationId == user.CorporationId
                    && (item.Status == WorkOrderStatus.InProgress
                        || (item.Status == WorkOrderStatus.Done
                            && item.ClientId == clientId.Value
                            && item.CompletedDate >= fromUtc)))
                .ToListAsync();

            DateTime nowUtc = DateTime.UtcNow;
            var events = new List<ScheduleEventDTO>();
            var busy = new List<(Guid? WorkshopId, DateTime Start, DateTime End)>();

            foreach (var order in orders)
            {
                var workshop = workshops.FirstOrDefault(item => item.WorkshopId == order.WorkshopId)
                    ?? workshops.FirstOrDefault();
                DateTime start = order.StartedDate ?? order.DateCreated ?? nowUtc;
                DateTime end = order.CompletedDate
                    ?? WorkshopHours.End(start, WorkshopHours.Hours(order), workshop);

                if (order.Status == WorkOrderStatus.InProgress)
                {
                    //Si ya paso el estimado y no ha terminado, el carro sigue ocupando el puesto
                    if (end < nowUtc) end = nowUtc;
                    busy.Add((workshop?.WorkshopId, start, end));
                }

                if (order.ClientId != clientId.Value) continue;

                bool done = order.Status == WorkOrderStatus.Done;
                string state = _localizer[done ? nameof(Resource.Agenda_Done) : nameof(Resource.Agenda_InProgress)];

                events.Add(new ScheduleEventDTO
                {
                    Id = order.WorkOrderId,
                    SourceId = order.WorkOrderId,
                    Title = $"#{order.WorkOrderNumber} {order.VehiclePlate ?? order.Vehicle?.Plate} · {state}",
                    StartUtc = start,
                    EndUtc = end,
                    Status = order.Status.ToString(),
                    Color = done ? "#6b3fa0" : "#1d55b0"
                });
            }

            foreach (var workshop in workshops)
            {
                events.AddRange(Availability(
                    workshop,
                    busy.Where(item => item.WorkshopId == workshop.WorkshopId)
                        .Select(item => (item.Start, item.End))
                        .ToList(),
                    workshops.Count > 1,
                    toUtc));
            }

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

            if (!loggedTechnicianId.HasValue && await IsTechnicianAsync(user))
            {
                return Fail(nameof(Resource.Generic_AuthIdFail));
            }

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
                    item.WorkOrderDetail!.WorkOrder!.Status != WorkOrderStatus.Cancelled);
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

    public async Task<ActionResponse<TechJobDTO>> GetTechnicianTaskAsync(
        Guid workOrderDetailId,
        string username)
    {
        try
        {
            var user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
            {
                return new ActionResponse<TechJobDTO>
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

            if (!loggedTechnicianId.HasValue && await IsTechnicianAsync(user))
            {
                return new ActionResponse<TechJobDTO>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }


            var query = _context.WorkOrderDetails
                .AsNoTracking()
                .Include(item => item.ServiceClient)
                .Include(item => item.Product)
                .Include(item => item.Technician)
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
                ? new ActionResponse<TechJobDTO>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                }
                : new ActionResponse<TechJobDTO>
                {
                    WasSuccess = true,
                    Result = TechJobMapper.ToDto(task)
                };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<TechJobDTO>(exception);
        }
    }

    // Un aviso por dia, desde hoy y por dos meses, con los puestos libres del taller
    private IEnumerable<ScheduleEventDTO> Availability(
        Workshop workshop,
        List<(DateTime Start, DateTime End)> busy,
        bool showName,
        DateTime toUtc)
    {
        TimeZoneInfo zone = WorkshopHours.Zone(workshop);
        DateTime today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;

        for (DateTime day = today; day < today.AddDays(60) && day < toUtc; day = day.AddDays(1))
        {
            //Mediodia local: asi el dia no cambia al convertirlo en el navegador
            DateTime noon = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(day.AddHours(12), DateTimeKind.Unspecified), zone);
            string title;
            string color;
            string textColor;

            if (!WorkshopHours.IsOpen(workshop, day.DayOfWeek))
            {
                title = _localizer[nameof(Resource.Agenda_Closed)];
                color = "#eceff5";
                textColor = "#5b6784";
            }
            else
            {
                int used = busy.Count(item =>
                    TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(item.Start, DateTimeKind.Utc), zone).Date <= day
                    && TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(item.End, DateTimeKind.Utc), zone).Date >= day);
                int free = Math.Max(workshop.Bays - used, 0);

                title = free == 0
                    ? _localizer[nameof(Resource.Agenda_Full)]
                    : string.Format(_localizer[nameof(Resource.Agenda_Free)], free, workshop.Bays);
                (color, textColor) = free == 0
                    ? ("#fde3e1", "#b3261e")
                    : free < workshop.Bays ? ("#fff1cc", "#8a5b00") : ("#dcf3e5", "#157a40");
            }

            yield return new ScheduleEventDTO
            {
                Id = Guid.NewGuid(),
                Title = showName ? $"{workshop.Name}: {title}" : title,
                StartUtc = noon,
                EndUtc = noon,
                Color = color,
                TextColor = textColor
            };
        }
    }

    private Task<bool> IsTechnicianAsync(Tamx.Domain.Entities.User user)
    {
        return _context.UserRoleDetails.AnyAsync(role =>
            role.UserId == user.Id
            && role.UserType == UserType.Technician);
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
            WorkOrderStatus.InProgress => "#1d55b0",
            WorkOrderStatus.Done => "#6b3fa0",
            WorkOrderStatus.Cancelled => "#212529",
            _ => "#6c757d"
        };
    }

    private static string GetTechnicianColor(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "#b7791f",
            WorkOrderDetailStatus.InProgress => "#1d55b0",
            WorkOrderDetailStatus.Testing => "#7c3aed",
            WorkOrderDetailStatus.Done => "#6b3fa0",
            _ => "#6c757d"
        };
    }
}
