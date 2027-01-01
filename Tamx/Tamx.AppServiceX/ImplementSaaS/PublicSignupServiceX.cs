using Tamx.AppService.InterfaceSaaS;
using Tamx.AppServiceX.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementSaaS;

public class PublicSignupServiceX : IPublicSignupServiceX
{
    private readonly IPublicSignupService _service;

    public PublicSignupServiceX(IPublicSignupService service)
    {
        _service = service;
    }

    public async Task<ActionResponse<LandingDTO>> GetLandingAsync() => await _service.GetLandingAsync();

    public async Task<ActionResponse<PlatformTermsDTO>> GetTermsAsync() => await _service.GetTermsAsync();

    public async Task<ActionResponse<IEnumerable<Country>>> CountriesComboAsync() => await _service.CountriesComboAsync();

    public async Task<ActionResponse<bool>> EmailIsFreeAsync(string? email) => await _service.EmailIsFreeAsync(email);

    public async Task<ActionResponse<SignupResultDTO>> RegisterAsync(SignupRequestDTO model, string frontUrl, string? sourceIp, string? userAgent)
        => await _service.RegisterAsync(model, frontUrl, sourceIp, userAgent);
}
