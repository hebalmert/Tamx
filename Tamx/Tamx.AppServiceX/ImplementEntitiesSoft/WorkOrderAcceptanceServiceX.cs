using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppServiceX.InterfaceEntitiesSoft;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesSoft;

public class WorkOrderAcceptanceServiceX : IWorkOrderAcceptanceServiceX
{
    private readonly IWorkOrderAcceptanceService _service;
    public WorkOrderAcceptanceServiceX(IWorkOrderAcceptanceService service) => _service = service;
    public Task<ActionResponse<WorkOrderAcceptance>> GenerateAsync(Guid workOrderId, string username) => _service.GenerateAsync(workOrderId, username);
    public Task<ActionResponse<byte[]>> GetDocumentAsync(Guid workOrderId, string username) => _service.GetDocumentAsync(workOrderId, username);
    public Task<ActionResponse<WorkOrderAcceptance>> SignAsync(Guid workOrderId, string signatureBase64, string username) => _service.SignAsync(workOrderId, signatureBase64, username);

    public Task<ActionResponse<bool>> SendAsync(Guid workOrderId, string username) => _service.SendAsync(workOrderId, username);
}
