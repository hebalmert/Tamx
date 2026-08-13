using Tamx.AppService.InterfacePayroll;
using Tamx.AppServiceX.InterfacePayroll;
using Tamx.Domain.EntitiesPayroll;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPayroll;

public class PayrollServiceX : IPayrollServiceX
{
    private readonly IPayrollService _service;

    public PayrollServiceX(IPayrollService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<PayrollPeriod>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<PayrollPeriod>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<PayrollPeriod>> GenerateAsync(PayrollGenerateDTO dto, string username)
    {
        return _service.GenerateAsync(dto, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
