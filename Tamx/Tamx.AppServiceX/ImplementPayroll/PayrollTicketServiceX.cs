using Tamx.AppService.InterfacePayroll;
using Tamx.AppServiceX.InterfacePayroll;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementPayroll;

public class PayrollTicketServiceX : IPayrollTicketServiceX
{
    private readonly IPayrollTicketService _service;

    public PayrollTicketServiceX(IPayrollTicketService service)
    {
        _service = service;
    }

    public Task<ActionResponse<byte[]>> GetAsync(Guid payrollDetailId, int offsetMinutes, string username)
    {
        return _service.GetAsync(payrollDetailId, offsetMinutes, username);
    }

    public Task<ActionResponse<bool>> SendAsync(Guid payrollDetailId, int offsetMinutes, string username)
    {
        return _service.SendAsync(payrollDetailId, offsetMinutes, username);
    }
}
