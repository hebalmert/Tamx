using Tamx.Domain.EntitiesEmails;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacesEmails;

public interface IEmailProviderSettingServiceX
{
    Task<ActionResponse<IEnumerable<EmailProviderSetting>>> GetAsync(PaginationDTO pagination, string username);

    Task<ActionResponse<EmailProviderSetting>> GetAsync(Guid id, string username);

    Task<ActionResponse<EmailProviderSetting>> AddAsync(EmailProviderSetting modelo, string username);

    Task<ActionResponse<EmailProviderSetting>> UpdateAsync(EmailProviderSetting modelo, string username);

    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);

    Task<ActionResponse<bool>> TestAsync(Guid id, string username);
}
