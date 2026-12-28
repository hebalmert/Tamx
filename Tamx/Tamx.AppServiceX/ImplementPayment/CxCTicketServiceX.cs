using Tamx.AppService.InterfacesPayment;
using Tamx.AppServiceX.InterfacePayment;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementPayment;

public class CxCTicketServiceX : ICxCTicketServiceX
{
    private readonly ICxCTicketService _service;

    public CxCTicketServiceX(ICxCTicketService service)
    {
        _service = service;
    }

    public Task<ActionResponse<byte[]>> GetAsync(Guid cxcBillId, Guid? paymentId, int offsetMinutes, string username)
    {
        return _service.GetAsync(cxcBillId, paymentId, offsetMinutes, username);
    }

    public Task<ActionResponse<bool>> SendAsync(Guid cxcBillId, int offsetMinutes, string username)
    {
        return _service.SendAsync(cxcBillId, offsetMinutes, username);
    }
}
