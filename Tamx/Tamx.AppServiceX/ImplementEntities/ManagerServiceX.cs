using Tamx.AppService.InterfaceEntities;
using Tamx.AppServiceX.InterfaceEntities;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.UnitOfWork.ImplementEntities;

public class ManagerServiceX : IManagerServiceX
{
    private readonly IManagerService _managerService;

    public ManagerServiceX(IManagerService managerService)
    {
        _managerService = managerService;
    }

    public async Task<ActionResponse<IEnumerable<Manager>>> GetAsync(PaginationDTO pagination)
    {
        return await _managerService.GetAsync(pagination);
    }

    public async Task<ActionResponse<Manager>> GetAsync(int id)
    {
        return await _managerService.GetAsync(id);
    }

    public async Task<ActionResponse<Manager>> UpdateAsync(Manager modelo, string frontUrl)
    {
        return await _managerService.UpdateAsync(modelo, frontUrl);
    }

    public async Task<ActionResponse<Manager>> AddAsync(Manager modelo, string frontUrl)
    {
        return await _managerService.AddAsync(modelo, frontUrl);
    }

    public async Task<ActionResponse<bool>> ResendActivationEmailAsync(int id, string frontUrl)
    {
        return await _managerService.ResendActivationEmailAsync(id, frontUrl);
    }

    public async Task<ActionResponse<bool>> DeleteAsync(int id)
    {
        return await _managerService.DeleteAsync(id);
    }
}
