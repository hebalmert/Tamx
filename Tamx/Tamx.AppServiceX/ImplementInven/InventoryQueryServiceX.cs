using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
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

    public Task<ActionResponse<IEnumerable<ProductStockDTO>>> GetStocksAsync(InventoryFilterDTO pagination, string username) => _service.GetStocksAsync(pagination, username);
    public Task<ActionResponse<IEnumerable<InventoryMovementDTO>>> GetMovementsAsync(InventoryFilterDTO pagination, string username) => _service.GetMovementsAsync(pagination, username);
    public Task<ActionResponse<InventorySummaryDTO>> GetSummaryAsync(InventoryFilterDTO filter, string username) => _service.GetSummaryAsync(filter, username);
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> StoragesComboAsync(string username) => _service.StoragesComboAsync(username);
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> TargetStoragesComboAsync(Guid sourceId, string username) => _service.TargetStoragesComboAsync(sourceId, username);
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> RemovalStoragesComboAsync(string username) => _service.RemovalStoragesComboAsync(username);
    public Task<ActionResponse<byte[]>> GetVoucherAsync(Guid movementId, int offsetMinutes, string username) => _service.GetVoucherAsync(movementId, offsetMinutes, username);
    public Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetTransfersAsync(InventoryFilterDTO pagination, string username) => _service.GetTransfersAsync(pagination, username);
    public Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetRemovalsAsync(InventoryFilterDTO pagination, string username) => _service.GetRemovalsAsync(pagination, username);
    public Task<ActionResponse<IEnumerable<GuidItemModel>>> StockProductsComboAsync(Guid storageId, string? filter, string username) => _service.StockProductsComboAsync(storageId, filter, username);
    public ActionResponse<IEnumerable<IntItemModel>> MovementTypesCombo() => _service.MovementTypesCombo();
}
