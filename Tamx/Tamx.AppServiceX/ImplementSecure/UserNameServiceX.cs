using Tamx.AppService.InterfacesSecure;
using Tamx.AppServiceX.InterfacesSecure;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.ServiceX.ImplementSecure;

public class UserNameServiceX : IUserNameServiceX
{
    private readonly IUserNameService _userNameService;

    public UserNameServiceX(IUserNameService userNameService)
    {
        _userNameService = userNameService;
    }

    public async Task<ActionResponse<bool>> IsFreeAsync(string? userName) => await _userNameService.IsFreeAsync(userName);

    public async Task<ActionResponse<List<string>>> SuggestAsync(string? firstName, string? lastName) => await _userNameService.SuggestAsync(firstName, lastName);
}
