using Tamx.DomainLogic.EntitiesSoftDTO;

namespace Tamx.xFiles.SignatureHelper;

public interface IPaymentTicketPdfService
{
    byte[] Create(PaymentTicketDTO model);
}
