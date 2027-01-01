using Tamx.Domain.Entities;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfaceSaaS;

public interface IPublicSignupService
{
    Task<ActionResponse<LandingDTO>> GetLandingAsync();

    Task<ActionResponse<PlatformTermsDTO>> GetTermsAsync();

    Task<ActionResponse<IEnumerable<Country>>> CountriesComboAsync();

    Task<ActionResponse<bool>> EmailIsFreeAsync(string? email);

    Task<ActionResponse<SignupResultDTO>> RegisterAsync(SignupRequestDTO model, string frontUrl, string? sourceIp, string? userAgent);
}
