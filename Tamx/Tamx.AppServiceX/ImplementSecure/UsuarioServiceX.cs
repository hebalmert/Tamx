using Tamx.AppService.InterfacesSecure;
using Tamx.AppServiceX.InterfacesSecure;
using Tamx.Domain.EntitesSoftSec;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.ServiceX.ImplementSecure;

public class UsuarioServiceX : IUsuarioServiceX
{
    private readonly IUsuarioService _usuarioService;

    public UsuarioServiceX(IUsuarioService usuarioService)
    {
        _usuarioService = usuarioService;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username) => await _usuarioService.ComboAsync(username);

    public async Task<ActionResponse<IEnumerable<Usuario>>> GetAsync(PaginationDTO pagination, string username) => await _usuarioService.GetAsync(pagination, username);

    public async Task<ActionResponse<Usuario>> GetAsync(Guid id, string username) => await _usuarioService.GetAsync(id, username);

    public async Task<ActionResponse<Usuario>> UpdateAsync(Usuario modelo, string urlFront, string username) => await _usuarioService.UpdateAsync(modelo, urlFront, username);

    public async Task<ActionResponse<Usuario>> AddAsync(Usuario modelo, string urlFront, string username) => await _usuarioService.AddAsync(modelo, urlFront, username);

    public async Task<ActionResponse<bool>> ResendActivationEmailAsync(
        Guid id,
        string urlFront,
        string username)
    {
        return await _usuarioService.ResendActivationEmailAsync(id, urlFront, username);
    }

    public async Task<ActionResponse<UserAccountCheckDTO>> CheckAccountAsync(string? userName, string? email, Guid? id, string username) => await _usuarioService.CheckAccountAsync(userName, email, id, username);

    public async Task<ActionResponse<IEnumerable<RoleOptionDTO>>> RoleOptionsAsync() => await _usuarioService.RoleOptionsAsync();

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => await _usuarioService.DeleteAsync(id, username);
}
