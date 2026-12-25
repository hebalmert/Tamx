using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfacesSecure;

public interface ITwoFactorServiceX
{
    Task<ActionResponse<TwoFactorStatusDTO>> GetStatusAsync(string username);

    Task<ActionResponse<TwoFactorSetupDTO>> GetSetupAsync(string username);

    Task<ActionResponse<List<string>>> EnableAsync(string username, string code);

    Task<ActionResponse<bool>> DisableAsync(string username, string code);

    Task<ActionResponse<List<string>>> ResetRecoveryCodesAsync(string username, string code);

    Task<ActionResponse<bool>> DisableForUserAsync(string targetUserName, string adminUserName);
}
