using Tamx.AppService.InterfacePersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPersonas;

public class PatientServiceX : IPatientServiceX
{
    private readonly IPatientService _service;
    public PatientServiceX(IPatientService service) => _service = service;
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter) => _service.ComboAsync(username, filter);
    public Task<ActionResponse<IEnumerable<Patient>>> GetAsync(PaginationDTO pagination, string username) => _service.GetAsync(pagination, username);
    public Task<ActionResponse<Patient>> GetAsync(Guid id, string username) => _service.GetAsync(id, username);
    public Task<ActionResponse<Patient>> AddAsync(Patient model, string username) => _service.AddAsync(model, username);
    public Task<ActionResponse<Patient>> UpdateAsync(Patient model, string username) => _service.UpdateAsync(model, username);
    public Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) => _service.DeleteAsync(id, username);
}
