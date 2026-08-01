using Tamx.AppService.InterfacesSecure;
using Tamx.AppServiceX.InterfacesSecure;
using Tamx.Domain.EntitesSoftSec;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.ServiceX.ImplementSecure;

public class UsuarioRoleServiceX : IUsuarioRoleServiceX
{
    private readonly IUsuarioRoleService _usuarioRoleService;

    public UsuarioRoleServiceX(IUsuarioRoleService usuarioRoleService)
    {
        _usuarioRoleService = usuarioRoleService;
    }

    public async Task<ActionResponse<IEnumerable<IntItemModel>>> ComboAsync() => await _usuarioRoleService.ComboAsync();

    public async Task<ActionResponse<IEnumerable<UsuarioRole>>> GetAsync(PaginationDTO pagination, string username) => await _usuarioRoleService.GetAsync(pagination, username);

    public async Task<ActionResponse<UsuarioRole>> GetAsync(Guid id, string username) => await _usuarioRoleService.GetAsync(id, username);

    public async Task<ActionResponse<UsuarioRole>> AddAsync(UsuarioRole modelo, string Email) => await _usuarioRoleService.AddAsync(modelo, Email);

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => await _usuarioRoleService.DeleteAsync(id, username);
}
