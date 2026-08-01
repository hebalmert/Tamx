using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementInven;

public class InventoryQueryServiceX : IInventoryQueryServiceX
{
    private readonly IInventoryQueryService _service;

    public InventoryQueryServiceX(IInventoryQueryService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<ProductStock>>> GetStocksAsync(PaginationDTO pagination, string username) => _service.GetStocksAsync(pagination, username);
    public Task<ActionResponse<IEnumerable<InventoryMovement>>> GetMovementsAsync(PaginationDTO pagination, string username) => _service.GetMovementsAsync(pagination, username);
}
