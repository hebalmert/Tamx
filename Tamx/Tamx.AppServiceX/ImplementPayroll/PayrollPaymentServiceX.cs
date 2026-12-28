using Tamx.AppService.InterfacePayroll;
using Tamx.AppServiceX.InterfacePayroll;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPayroll;

public class PayrollPaymentServiceX : IPayrollPaymentServiceX
{
    private readonly IPayrollPaymentService _service;

    public PayrollPaymentServiceX(IPayrollPaymentService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<PayrollPaymentDTO>>> GetAsync(PaginationDTO pagination, Guid? employeeId, int offsetMinutes, string username)
    {
        return _service.GetAsync(pagination, employeeId, offsetMinutes, username);
    }

    public Task<ActionResponse<PayrollPaymentSummaryDTO>> GetSummaryAsync(PaginationDTO pagination, Guid? employeeId, int offsetMinutes, string username)
    {
        return _service.GetSummaryAsync(pagination, employeeId, offsetMinutes, username);
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchEmployeesAsync(string? filter, string username)
    {
        return _service.SearchEmployeesAsync(filter, username);
    }
}
