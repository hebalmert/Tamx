using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesSecure;

public interface ITwoFactorService
{
    //Como esta parado el usuario: si la tiene activa, cuantos codigos de respaldo le
    //quedan.
    Task<ActionResponse<TwoFactorStatusDTO>> GetStatusAsync(string username);

    //La clave y el QR para enrolar el Authenticator. No activa nada todavia.
    Task<ActionResponse<TwoFactorSetupDTO>> GetSetupAsync(string username);

    //Confirma con el primer codigo y la deja activa. Devuelve los codigos de respaldo,
    //que se muestran UNA sola vez.
    Task<ActionResponse<List<string>>> EnableAsync(string username, string code);

    //La apaga. Pide el codigo para que nadie la quite desde una sesion ajena.
    Task<ActionResponse<bool>> DisableAsync(string username, string code);

    //Genera otros diez codigos y descarta los viejos.
    Task<ActionResponse<List<string>>> ResetRecoveryCodesAsync(string username, string code);

    //El Admin se la apaga a quien perdio el telefono. No pide codigo: por eso solo
    //puede hacerlo un administrador, y queda dicho quien lo hizo.
    Task<ActionResponse<bool>> DisableForUserAsync(string targetUserName, string adminUserName);
}
