using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceEntitiesGen;

public interface IRegisterServiceX
{
    Task<ActionResponse<Register>> GetAsync(string username);
}
