using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface ITechnicianServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<Technician>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Technician>> GetAsync(Guid id, string username);
    Task<ActionResponse<Technician>> UpdateAsync(Technician model, string frontUrl, string username);
    Task<ActionResponse<Technician>> AddAsync(Technician model, string username, string frontUrl);
    Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string frontUrl, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
