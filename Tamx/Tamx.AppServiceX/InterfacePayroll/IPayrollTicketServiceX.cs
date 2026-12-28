using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfacePayroll;

public interface IPayrollTicketServiceX
{
    Task<ActionResponse<byte[]>> GetAsync(Guid payrollDetailId, int offsetMinutes, string username);

    Task<ActionResponse<bool>> SendAsync(Guid payrollDetailId, int offsetMinutes, string username);
}
