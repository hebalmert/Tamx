using Tamx.Domain.Entities;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceSaaS;

public interface IPlatformSettingServiceX
{
    Task<ActionResponse<PlatformSetting>> GetAsync();

    Task<ActionResponse<PlatformSetting>> SaveAsync(PlatformSetting model);
}
