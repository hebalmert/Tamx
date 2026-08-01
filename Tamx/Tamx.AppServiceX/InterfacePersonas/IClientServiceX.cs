using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IClientServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter);
    Task<ActionResponse<IEnumerable<Client>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<Client>> GetAsync(Guid id, string username);
    Task<ActionResponse<Client>> UpdateAsync(Client model, string frontUrl, string username);
    Task<ActionResponse<Client>> AddAsync(Client model, string username, string frontUrl);
    Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string frontUrl, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
