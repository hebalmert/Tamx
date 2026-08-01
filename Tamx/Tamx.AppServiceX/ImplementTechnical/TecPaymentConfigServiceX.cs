using Tamx.AppService.InterfaceTechnical;
using Tamx.AppServiceX.InterfaceTechnical;
using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementTechnical;

public class TecPaymentConfigServiceX : ITecPaymentConfigServiceX
{
    private readonly ITecPaymentConfigService _service;
    public TecPaymentConfigServiceX(ITecPaymentConfigService service) => _service = service;
    public Task<ActionResponse<TecPaymentConfig>> GetByTechnicianAsync(Guid technicianId, string username) => _service.GetByTechnicianAsync(technicianId, username);
    public Task<ActionResponse<TecPaymentConfig>> AddAsync(TecPaymentConfig model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<TecPaymentConfig>> UpdateAsync(TecPaymentConfig model, string username) => _service.UpdateAsync(model, username);
}
