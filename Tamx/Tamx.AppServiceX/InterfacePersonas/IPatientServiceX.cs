using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IPatientServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter);
    Task<ActionResponse<IEnumerable<Patient>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Patient>> GetAsync(Guid id, string username);
    Task<ActionResponse<Patient>> AddAsync(Patient model, string username);
    Task<ActionResponse<Patient>> UpdateAsync(Patient model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
