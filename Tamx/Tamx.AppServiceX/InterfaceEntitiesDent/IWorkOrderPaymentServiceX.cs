using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesDent;

public interface IWorkOrderPaymentServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderPayment>>> GetAsync(Guid workOrderId, string username);
    Task<ActionResponse<WorkOrderPayment>> AddAsync(WorkOrderPayment model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
