using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfacePayment;

public interface ICxPTicketServiceX
{
    Task<ActionResponse<byte[]>> GetAsync(Guid cxpBillId, Guid? paymentId, int offsetMinutes, string username);

    Task<ActionResponse<bool>> SendAsync(Guid cxpBillId, int offsetMinutes, string username);
}
