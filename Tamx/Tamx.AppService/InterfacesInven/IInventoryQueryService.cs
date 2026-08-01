using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacesInven;

public interface IInventoryQueryService
{
    Task<ActionResponse<IEnumerable<ProductStock>>> GetStocksAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<IEnumerable<InventoryMovement>>> GetMovementsAsync(PaginationDTO pagination, string username);
}
