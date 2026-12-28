using Tamx.Domain.EntitiesPayroll;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePayroll;

public interface IEmployeeServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<Employee>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Employee>> GetAsync(Guid id, string username);
    Task<ActionResponse<Employee>> AddAsync(Employee model, string username);
    Task<ActionResponse<Employee>> UpdateAsync(Employee model, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchUsersAsync(string? filter, string username);
    Task<ActionResponse<Employee>> GetFromUserAsync(Guid usuarioId, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
