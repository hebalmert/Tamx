using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacePayroll;

public interface IPayrollTicketService
{
    Task<ActionResponse<byte[]>> GetAsync(Guid payrollDetailId, int offsetMinutes, string username);

    Task<ActionResponse<bool>> SendAsync(Guid payrollDetailId, int offsetMinutes, string username);

    //Borra los tickets guardados de una nomina eliminada
    Task RemoveAsync(List<Guid> payrollDetailIds);
}
