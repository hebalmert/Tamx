using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesSecure;

//Usuario de login: es unico en todo el sistema, sin importar la corporacion
public interface IUserNameService
{
    Task<ActionResponse<bool>> IsFreeAsync(string? userName);

    Task<ActionResponse<List<string>>> SuggestAsync(string? firstName, string? lastName);
}
