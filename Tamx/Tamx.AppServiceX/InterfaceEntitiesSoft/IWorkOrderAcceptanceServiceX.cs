using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesSoft;

public interface IWorkOrderAcceptanceServiceX
{
    Task<ActionResponse<WorkOrderAcceptance>> GenerateAsync(Guid workOrderId, string username);
    Task<ActionResponse<byte[]>> GetDocumentAsync(Guid workOrderId, string username);
    Task<ActionResponse<WorkOrderAcceptance>> SignAsync(Guid workOrderId, string signatureBase64, string username);
    Task<ActionResponse<bool>> SendAsync(Guid workOrderId, string username);
}
