using Tamx.Domain.EntitiesPayroll;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePayroll;

public interface IPayrollServiceX
{
    Task<ActionResponse<IEnumerable<PayrollPeriod>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<PayrollPeriod>> GetAsync(Guid id, string username);
    Task<ActionResponse<PayrollPeriod>> GenerateAsync(PayrollGenerateDTO dto, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
