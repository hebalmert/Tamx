using Tamx.AppService.InterfacesSecure;
using Tamx.AppServiceX.InterfacesSecure;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.UnitOfWork.ImplementSecure;

//Fachada: reenvia al servicio. Es lo que inyecta el controlador.
public class TwoFactorServiceX : ITwoFactorServiceX
{
    private readonly ITwoFactorService _twoFactorService;

    public TwoFactorServiceX(ITwoFactorService twoFactorService)
    {
        _twoFactorService = twoFactorService;
    }

    public async Task<ActionResponse<TwoFactorStatusDTO>> GetStatusAsync(string username)
        => await _twoFactorService.GetStatusAsync(username);

    public async Task<ActionResponse<TwoFactorSetupDTO>> GetSetupAsync(string username)
        => await _twoFactorService.GetSetupAsync(username);

    public async Task<ActionResponse<List<string>>> EnableAsync(string username, string code)
        => await _twoFactorService.EnableAsync(username, code);

    public async Task<ActionResponse<bool>> DisableAsync(string username, string code)
        => await _twoFactorService.DisableAsync(username, code);

    public async Task<ActionResponse<List<string>>> ResetRecoveryCodesAsync(string username, string code)
        => await _twoFactorService.ResetRecoveryCodesAsync(username, code);

    public async Task<ActionResponse<bool>> DisableForUserAsync(string targetUserName, string adminUserName)
        => await _twoFactorService.DisableForUserAsync(targetUserName, adminUserName);
}
