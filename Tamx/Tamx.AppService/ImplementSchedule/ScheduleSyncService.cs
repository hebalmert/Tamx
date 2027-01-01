using Tamx.AppInfra;
using Tamx.AppService.InterfaceSchedule;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSchedule;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.EnumTypes;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementSchedule;

public class ScheduleSyncService : IScheduleSyncService
{
    private readonly DataContext _context;

    public ScheduleSyncService(DataContext context)
    {
        _context = context;
    }

    public async Task SyncWorkOrderAsync(Guid workOrderId, User user)
    {
        var order = await _context.WorkOrders
            .Include(item => item.Client)
            .Include(item => item.Vehicle)
            .Include(item => item.Details!)
                .ThenInclude(detail => detail.ServiceClient)
            .FirstOrDefaultAsync(item =>
                item.WorkOrderId == workOrderId
                && item.CorporationId == user.CorporationId);

        if (order == null)
        {
            return;
        }

        var schedule = await _context.WorkOrderSchedules
            .FirstOrDefaultAsync(item => item.WorkOrderId == workOrderId);
        DateTime nowUtc = DateTime.UtcNow;
        string userName = $"{user.FirstName} {user.LastName}".Trim();

        if (order.Status is WorkOrderStatus.Draft or WorkOrderStatus.Cancelled)
        {
            order.StartedDate = null;
            if (schedule != null) _context.WorkOrderSchedules.Remove(schedule);
            return;
        }

        if (order.Status == WorkOrderStatus.InProgress) order.StartedDate ??= nowUtc;

        Workshop? workshop = await _context.Workshops
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.WorkshopId == order.WorkshopId
                && item.CorporationId == order.CorporationId);

        DateTime startUtc = order.StartedDate ?? order.DateCreated ?? nowUtc;
        DateTime endUtc = order.CompletedDate
            ?? WorkshopHours.End(startUtc, WorkshopHours.Hours(order), workshop);

        if (schedule == null)
        {
            schedule = new WorkOrderSchedule
            {
                WorkOrderId = order.WorkOrderId,
                DateCreatedUtc = nowUtc,
                CorporationId = order.CorporationId
            };

            _context.WorkOrderSchedules.Add(schedule);
        }

        schedule.Title = BuildWorkOrderTitle(order.WorkOrderNumber, order.Client?.BusinessName);
        schedule.DateFromUtc = startUtc;
        schedule.DateEndUtc = endUtc;
        schedule.Status = order.Status;
        schedule.LastModifiedUtc = nowUtc;
        schedule.UserId = user.Id;
        schedule.UserByName = userName;
    }

    public async Task SyncWorkOrderDetailsAsync(Guid workOrderId, User user)
    {
        var detailIds = await _context.WorkOrderDetails
            .Where(item => item.WorkOrderId == workOrderId)
            .Select(item => item.WorkOrderDetailId)
            .ToListAsync();

        foreach (Guid detailId in detailIds)
        {
            await SyncWorkOrderDetailAsync(detailId, user);
        }
    }

    public async Task SyncWorkOrderDetailAsync(Guid workOrderDetailId, User user)
    {
        var detail = await _context.WorkOrderDetails
            .Include(item => item.WorkOrder)
            .Include(item => item.ServiceClient)
            .Include(item => item.Technician)
            .FirstOrDefaultAsync(item =>
                item.WorkOrderDetailId == workOrderDetailId
                && item.CorporationId == user.CorporationId);
        var schedule = await _context.TechnicianSchedules
            .FirstOrDefaultAsync(item =>
                item.WorkOrderDetailId == workOrderDetailId);

        if (detail?.TechnicianId == null || detail.WorkOrder == null)
        {
            if (schedule != null)
            {
                _context.TechnicianSchedules.Remove(schedule);
            }

            return;
        }

        DateTime nowUtc = DateTime.UtcNow;

        if (schedule == null)
        {
            schedule = new TechnicianSchedule
            {
                WorkOrderDetailId = detail.WorkOrderDetailId,
                DateCreatedUtc = nowUtc,
                CorporationId = detail.CorporationId
            };

            _context.TechnicianSchedules.Add(schedule);
        }

        schedule.TechnicianId = detail.TechnicianId.Value;
        schedule.Title = BuildTechnicianTitle(
            detail.WorkOrder.WorkOrderNumber,
            detail.ServiceClient?.ServiceName,
            detail.Technician?.FirstName,
            detail.Technician?.LastName);
        schedule.DateFromUtc = detail.WorkOrder.DateCreated ?? nowUtc;
        schedule.DateEndUtc = detail.WorkOrder.DueDate;
        schedule.Status = detail.Status;
        schedule.LastModifiedUtc = nowUtc;
        schedule.UserId = user.Id;
        schedule.UserByName = $"{user.FirstName} {user.LastName}".Trim();
    }

    private static string BuildWorkOrderTitle(int number, string? clientName)
    {
        return string.IsNullOrWhiteSpace(clientName)
            ? $"Work order #{number}"
            : $"Work order #{number} - {clientName}";
    }

    private static string BuildTechnicianTitle(
        int number,
        string? serviceName,
        string? firstName,
        string? lastName)
    {
        string technicianName = $"{firstName} {lastName}".Trim();
        return $"#{number} - {serviceName} - {technicianName}";
    }
}
