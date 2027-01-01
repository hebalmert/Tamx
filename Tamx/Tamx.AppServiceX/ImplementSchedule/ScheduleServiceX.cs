using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppService.InterfaceSchedule;
using Tamx.AppServiceX.InterfaceSchedule;
using Tamx.Domain.EntitiesSchedule;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.AppServiceX.ImplementSchedule;

public class ScheduleServiceX : IScheduleServiceX
{
    private readonly IScheduleService _service;

    public ScheduleServiceX(IScheduleService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> GetTechnicianOptionsAsync(
        string username,
        bool all = false)
    {
        return _service.GetTechnicianOptionsAsync(username, all);
    }

    public Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetWorkOrdersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string username)
    {
        return _service.GetWorkOrdersAsync(fromUtc, toUtc, username);
    }

    public Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetClientWorkOrdersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string username)
    {
        return _service.GetClientWorkOrdersAsync(fromUtc, toUtc, username);
    }

    public Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetTechniciansAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? technicianId,
        string username)
    {
        return _service.GetTechniciansAsync(
            fromUtc,
            toUtc,
            technicianId,
            username);
    }

    public Task<ActionResponse<TechJobDTO>> GetTechnicianTaskAsync(
        Guid workOrderDetailId,
        string username)
    {
        return _service.GetTechnicianTaskAsync(
            workOrderDetailId,
            username);
    }
}
