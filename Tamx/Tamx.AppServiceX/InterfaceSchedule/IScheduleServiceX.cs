using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.Domain.EntitiesSchedule;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.AppServiceX.InterfaceSchedule;

public interface IScheduleServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> GetTechnicianOptionsAsync(
        string username,
        bool all = false);

    Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetWorkOrdersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string username);

    Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetClientWorkOrdersAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string username);

    Task<ActionResponse<IEnumerable<ScheduleEventDTO>>> GetTechniciansAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? technicianId,
        string username);

    Task<ActionResponse<TechJobDTO>> GetTechnicianTaskAsync(
        Guid workOrderDetailId,
        string username);
}
