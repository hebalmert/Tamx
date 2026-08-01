using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppServiceX.InterfaceEntitiesGen;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementEntitiesGen;

public class TaxServiceX : ITaxServiceX
{
    private readonly ITaxService _service;

    public TaxServiceX(ITaxService service)
    {
        _service = service;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        return await _service.ComboAsync(username);
    }

    public async Task<ActionResponse<IEnumerable<Tax>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        return await _service.GetAsync(pagination, username);
    }

    public async Task<ActionResponse<Tax>> GetAsync(Guid id, string username)
    {
        return await _service.GetAsync(id, username);
    }

    public async Task<ActionResponse<Tax>> AddAsync(Tax model, string username)
    {
        return await _service.AddAsync(model, username);
    }

    public async Task<ActionResponse<Tax>> UpdateAsync(Tax model, string username)
    {
        return await _service.UpdateAsync(model, username);
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        return await _service.DeleteAsync(id, username);
    }
}
