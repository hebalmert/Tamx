using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePayroll;

public interface IPayrollPaymentServiceX
{
    Task<ActionResponse<IEnumerable<PayrollPaymentDTO>>> GetAsync(PaginationDTO pagination, Guid? employeeId, int offsetMinutes, string username);

    Task<ActionResponse<PayrollPaymentSummaryDTO>> GetSummaryAsync(PaginationDTO pagination, Guid? employeeId, int offsetMinutes, string username);

    Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchEmployeesAsync(string? filter, string username);
}
