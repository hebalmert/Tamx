using Tamx.DomainLogic.EntitiesDentDTO;

namespace Tamx.xFiles.SignatureHelper;

public interface IWorkOrderAcceptancePdfService
{
    byte[] Create(WorkOrderAcceptancePdfDTO model);
}
