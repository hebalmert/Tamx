using Tamx.DomainLogic.EntitiesSoftDTO;

namespace Tamx.xFiles.SignatureHelper;

public interface IInvoicePdfService
{
    byte[] Create(InvoicePdfDTO model);
}
