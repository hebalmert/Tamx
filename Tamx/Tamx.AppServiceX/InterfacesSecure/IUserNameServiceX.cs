using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfacesSecure;

public interface IUserNameServiceX
{
    Task<ActionResponse<bool>> IsFreeAsync(string? userName);

    Task<ActionResponse<List<string>>> SuggestAsync(string? firstName, string? lastName);
}
