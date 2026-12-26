using Tamx.DomainLogic.EntitiesSoftDTO;

namespace Tamx.xFiles.SignatureHelper;

public interface IWorkOrderAcceptancePdfService
{
    byte[] Create(WorkOrderAcceptancePdfDTO model);
}
