using Tamx.Domain.Entities;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfaceSaaS;

public interface IPlatformSettingService
{
    Task<ActionResponse<PlatformSetting>> GetAsync();

    Task<ActionResponse<PlatformSetting>> SaveAsync(PlatformSetting model);
}
