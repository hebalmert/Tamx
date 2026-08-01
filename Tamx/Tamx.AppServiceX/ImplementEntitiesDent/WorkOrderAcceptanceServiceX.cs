using Tamx.AppService.InterfacesEntitiesDent;
using Tamx.AppServiceX.InterfaceEntitiesDent;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesDent;

public class WorkOrderAcceptanceServiceX : IWorkOrderAcceptanceServiceX
{
    private readonly IWorkOrderAcceptanceService _service;
    public WorkOrderAcceptanceServiceX(IWorkOrderAcceptanceService service) => _service = service;
    public Task<ActionResponse<WorkOrderAcceptance>> GenerateAsync(Guid workOrderId, string username) => _service.GenerateAsync(workOrderId, username);
    public Task<ActionResponse<string>> GetPreviewUrlAsync(Guid workOrderId, string username) => _service.GetPreviewUrlAsync(workOrderId, username);
    public Task<ActionResponse<WorkOrderAcceptance>> SignAsync(Guid workOrderId, string signatureBase64, string username) => _service.SignAsync(workOrderId, signatureBase64, username);
}
