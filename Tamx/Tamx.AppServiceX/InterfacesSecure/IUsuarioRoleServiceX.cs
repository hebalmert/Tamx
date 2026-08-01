using Tamx.Domain.EntitesSoftSec;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacesSecure;

public interface IUsuarioRoleServiceX
{
    Task<ActionResponse<IEnumerable<IntItemModel>>> ComboAsync();

    Task<ActionResponse<IEnumerable<UsuarioRole>>> GetAsync(PaginationDTO pagination, string username);

    Task<ActionResponse<UsuarioRole>> GetAsync(Guid id, string username);

    Task<ActionResponse<UsuarioRole>> AddAsync(UsuarioRole modelo, string Email);

    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
