using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesPayment;

public interface ICxCTicketService
{
    //paymentId vacio = el recibo final si la cuenta esta pagada, o el del ultimo abono
    Task<ActionResponse<byte[]>> GetAsync(Guid cxcBillId, Guid? paymentId, int offsetMinutes, string username);

    Task<ActionResponse<bool>> SendAsync(Guid cxcBillId, int offsetMinutes, string username);

    //Guarda el recibo final de una cuenta pagada. Si falla, el pago no se afecta
    Task StoreAsync(Guid cxcBillId, int offsetMinutes, string username);
}
