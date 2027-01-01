using Tamx.AppService.InterfaceSaaS;
using Tamx.AppServiceX.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementSaaS;

public class PlatformSettingServiceX : IPlatformSettingServiceX
{
    private readonly IPlatformSettingService _service;

    public PlatformSettingServiceX(IPlatformSettingService service)
    {
        _service = service;
    }

    public async Task<ActionResponse<PlatformSetting>> GetAsync() => await _service.GetAsync();

    public async Task<ActionResponse<PlatformSetting>> SaveAsync(PlatformSetting model) => await _service.SaveAsync(model);
}
