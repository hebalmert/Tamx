using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesPayment;

public interface ICxPTicketService
{
    //paymentId vacio = el recibo final si la cuenta esta pagada, o el del ultimo abono
    Task<ActionResponse<byte[]>> GetAsync(Guid cxpBillId, Guid? paymentId, int offsetMinutes, string username);

    Task<ActionResponse<bool>> SendAsync(Guid cxpBillId, int offsetMinutes, string username);

    //Guarda el recibo final de una cuenta pagada. Si falla, el pago no se afecta
    Task StoreAsync(Guid cxpBillId, int offsetMinutes, string username);
}
