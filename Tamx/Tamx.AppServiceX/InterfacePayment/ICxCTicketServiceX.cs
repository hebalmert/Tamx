using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfacePayment;

public interface ICxCTicketServiceX
{
    Task<ActionResponse<byte[]>> GetAsync(Guid cxcBillId, Guid? paymentId, int offsetMinutes, string username);

    Task<ActionResponse<bool>> SendAsync(Guid cxcBillId, int offsetMinutes, string username);
}
