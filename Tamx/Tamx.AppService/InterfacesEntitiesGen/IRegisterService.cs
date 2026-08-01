using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesEntitiesGen;

public interface IRegisterService
{
    Task<ActionResponse<Register>> GetAsync(string username);

    Task<int> GetNextNumberAsync(RegisterNumberType numberType, int corporationId);
}
