using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfaceTechnical;

public interface ITecPaymentConfigService
{
    Task<ActionResponse<TecPaymentConfig>> GetByTechnicianAsync(Guid technicianId, string username);
    Task<ActionResponse<TecPaymentConfig>> AddAsync(TecPaymentConfig model, string username);
    Task<ActionResponse<TecPaymentConfig>> UpdateAsync(TecPaymentConfig model, string username);
}
