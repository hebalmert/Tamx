using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderAcceptanceServiceX
{
    Task<ActionResponse<WorkOrderAcceptance>> GenerateAsync(Guid workOrderId, string username);
    Task<ActionResponse<string>> GetPreviewUrlAsync(Guid workOrderId, string username);
    Task<ActionResponse<WorkOrderAcceptance>> SignAsync(Guid workOrderId, string signatureBase64, string username);
}
