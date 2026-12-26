using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class WorkOrderPaymentServiceX : IWorkOrderPaymentServiceX
{
    private readonly IWorkOrderPaymentService _service;

    public WorkOrderPaymentServiceX(IWorkOrderPaymentService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<WorkOrderPayment>>> GetAsync(Guid workOrderId, string username) => _service.GetAsync(workOrderId, username);
    public Task<ActionResponse<WorkOrderPayment>> AddAsync(WorkOrderPayment model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
}
