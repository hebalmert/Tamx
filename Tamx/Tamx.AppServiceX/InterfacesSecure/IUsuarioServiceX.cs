using Tamx.Domain.EntitesSoftSec;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacesSecure;

public interface IUsuarioServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);

    Task<ActionResponse<IEnumerable<Usuario>>> GetAsync(PaginationDTO pagination, string username);

    Task<ActionResponse<Usuario>> GetAsync(Guid id, string username);

    Task<ActionResponse<Usuario>> UpdateAsync(Usuario modelo, string UrlFront, string username);

    Task<ActionResponse<Usuario>> AddAsync(Usuario modelo, string urlFront, string username);

    Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string urlFront, string username);

    Task<ActionResponse<UserAccountCheckDTO>> CheckAccountAsync(string? userName, string? email, Guid? id, string username);

    Task<ActionResponse<IEnumerable<RoleOptionDTO>>> RoleOptionsAsync();

    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
