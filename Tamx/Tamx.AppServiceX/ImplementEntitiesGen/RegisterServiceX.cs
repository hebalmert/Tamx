using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementEntitiesGen;

public class RegisterServiceX : IRegisterServiceX
{
    private readonly IRegisterService _service;

    public RegisterServiceX(IRegisterService service)
    {
        _service = service;
    }

    public async Task<ActionResponse<Register>> GetAsync(string username)
    {
        return await _service.GetAsync(username);
    }
}
