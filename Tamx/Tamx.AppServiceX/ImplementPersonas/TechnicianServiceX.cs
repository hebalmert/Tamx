using Tamx.AppService.InterfacePersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPersonas;

public class TechnicianServiceX : ITechnicianServiceX
{
    private readonly ITechnicianService _service;
    public TechnicianServiceX(ITechnicianService service) => _service = service;
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username) => _service.ComboAsync(username);
    public Task<ActionResponse<IEnumerable<Technician>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Technician>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Technician>> UpdateAsync(Technician model, string frontUrl, string username) => _service.UpdateAsync(model, frontUrl, username);
    public Task<ActionResponse<Technician>> AddAsync(Technician model, string username, string frontUrl) => _service.AddAsync(model, username, frontUrl);
    public Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string frontUrl, string username) => _service.ResendActivationEmailAsync(id, frontUrl, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
}
