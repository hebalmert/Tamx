using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderPaymentServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderPayment>>> GetAsync(Guid workOrderId, string username);
    Task<ActionResponse<WorkOrderPayment>> AddAsync(WorkOrderPayment model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
