using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceTechnical;

public interface ITecPaymentConfigServiceX
{
    Task<ActionResponse<TecPaymentConfig>> GetByTechnicianAsync(Guid technicianId, string username);
    Task<ActionResponse<TecPaymentConfig>> AddAsync(TecPaymentConfig model, string username);
    Task<ActionResponse<TecPaymentConfig>> UpdateAsync(TecPaymentConfig model, string username);
}
