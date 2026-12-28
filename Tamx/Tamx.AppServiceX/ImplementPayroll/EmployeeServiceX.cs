using Tamx.AppService.InterfacePayroll;
using Tamx.AppServiceX.InterfacePayroll;
using Tamx.Domain.EntitiesPayroll;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPayroll;

public class EmployeeServiceX : IEmployeeServiceX
{
    private readonly IEmployeeService _service;

    public EmployeeServiceX(IEmployeeService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        return _service.ComboAsync(username);
    }

    public Task<ActionResponse<IEnumerable<Employee>>> GetAsync(PaginationDTO pagination, string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<Employee>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<Employee>> AddAsync(Employee model, string username)
    {
        return _service.AddAsync(model, username);
    }

    public Task<ActionResponse<Employee>> UpdateAsync(Employee model, string username)
    {
        return _service.UpdateAsync(model, username);
    }

    public Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchUsersAsync(string? filter, string username)
    {
        return _service.SearchUsersAsync(filter, username);
    }

    public Task<ActionResponse<Employee>> GetFromUserAsync(Guid usuarioId, string username)
    {
        return _service.GetFromUserAsync(usuarioId, username);
    }

    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return _service.DeleteAsync(id, username);
    }
}
