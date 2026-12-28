using Tamx.AppService.InterfacesPayment;
using Tamx.AppServiceX.InterfacePayment;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementPayment;

public class CxPTicketServiceX : ICxPTicketServiceX
{
    private readonly ICxPTicketService _service;

    public CxPTicketServiceX(ICxPTicketService service)
    {
        _service = service;
    }

    public Task<ActionResponse<byte[]>> GetAsync(Guid cxpBillId, Guid? paymentId, int offsetMinutes, string username)
    {
        return _service.GetAsync(cxpBillId, paymentId, offsetMinutes, username);
    }

    public Task<ActionResponse<bool>> SendAsync(Guid cxpBillId, int offsetMinutes, string username)
    {
        return _service.SendAsync(cxpBillId, offsetMinutes, username);
    }
}
